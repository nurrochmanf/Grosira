-- ============================================================
-- GROSIRA - Harga per satuan, penerimaan bertahap, dan surat jalan
-- Jalankan: psql -U postgres -d grosira -f 008_harga_satuan_penerimaan_pengiriman.sql
--
-- Tiga hal yang ditambahkan berkas ini:
--   1. aturan_harga.satuan_id - harga boleh dibedakan menurut satuan yang
--      dipakai saat menjual, bukan hanya menurut banyaknya barang.
--   2. penerimaan             - satu kedatangan barang atas sebuah pesanan.
--      Pesanan boleh datang bertahap; tiap kedatangan melahirkan hutangnya
--      sendiri, karena kewajiban bayar lahir per barang yang benar-benar tiba.
--   3. pengiriman             - surat jalan: bukti barang diserahkan ke
--      pelanggan dan diterima oleh orang yang menandatanganinya.
--
-- Berkas ini hanya menambah tabel dan kolom, aman dijalankan pada basis data
-- yang sudah berisi data.
-- ============================================================

-- ------------------------------------------------------------
-- 1. Harga per satuan
--
-- Sebelum ini, "beli banyak jadi lebih murah" hanya bisa dinyatakan lewat
-- qty_min_dasar. Itu tidak cukup untuk toko grosir: membeli 24 pcs eceran
-- tidak sama dengan membeli 1 dus tersegel, walaupun isinya sama-sama 24.
-- Yang pertama dilayani satu per satu dari rak, yang kedua diangkat sekali
-- dari gudang. satuan_id membuat perbedaan itu bisa dinyatakan langsung.
--
-- NULL = aturan berlaku untuk satuan apa pun (perilaku lama, tetap jalan).
-- harga_dasar tetap disimpan per satuan dasar supaya seluruh perhitungan
-- laba, harga minimum, dan kartu stok tidak perlu tahu soal satuan.
-- ------------------------------------------------------------
ALTER TABLE aturan_harga
    ADD COLUMN satuan_id uuid REFERENCES produk_satuan(id) ON DELETE CASCADE;

-- Harga per satuan dasar sekarang sering menjadi hasil bagi: "Rp 100.000 per
-- dus isi 24" turun menjadi 4.166,6667 per pcs. Dengan dua angka di belakang
-- koma, angka itu terpotong menjadi 4.166,67 dan dikalikan balik menjadi
-- Rp 100.000,08 -- selisih delapan rupiah yang muncul di layar kasir tanpa
-- sebab yang bisa dijelaskan ke pelanggan. Empat angka membuat pembulatan
-- kembali ke rupiah utuh.
ALTER TABLE aturan_harga ALTER COLUMN harga_dasar TYPE numeric(18,4);

DROP INDEX IF EXISTS ix_aturan_harga_produk;
CREATE INDEX ix_aturan_harga_produk ON aturan_harga(produk_id, aktif, satuan_id);

-- Satu produk tidak boleh punya dua aturan yang persis sama sasarannya --
-- kalau tidak, harga mana yang menang menjadi kebetulan urutan baris.
-- COALESCE dipakai karena NULL tidak pernah dianggap sama dengan NULL
-- oleh UNIQUE biasa, sehingga duplikat "berlaku untuk semua" akan lolos.
CREATE UNIQUE INDEX ux_aturan_harga_sasaran ON aturan_harga(
    produk_id,
    COALESCE(pelanggan_id,   '00000000-0000-0000-0000-000000000000'::uuid),
    COALESCE(level_harga_id, '00000000-0000-0000-0000-000000000000'::uuid),
    COALESCE(satuan_id,      '00000000-0000-0000-0000-000000000000'::uuid),
    qty_min_dasar
);

-- ------------------------------------------------------------
-- 2. Penerimaan barang bertahap
--
-- Pemasok grosir rutin mengirim kurang dari yang dipesan. Sebelum ini
-- penerimaan bersifat sekali jalan: seluruh pesanan masuk stok, atau tidak
-- sama sekali. Akibatnya pesanan yang datang separuh hanya punya dua jalan
-- keluar yang dua-duanya salah -- menerima penuh (stok jadi bohong) atau
-- menunda sampai sisanya datang (barang di gudang tidak tercatat).
-- ------------------------------------------------------------

-- 'Sebagian' = sudah ada barang yang masuk, tapi belum semuanya.
ALTER TABLE pembelian DROP CONSTRAINT IF EXISTS pembelian_status_check;
ALTER TABLE pembelian ADD CONSTRAINT pembelian_status_check
    CHECK (status IN ('Draft','Dipesan','Sebagian','Diterima','Batal'));

-- Pembatalan pesanan dicatat sealasan dan sejelas pembatalan nota.
ALTER TABLE pembelian ADD COLUMN alasan_batal     text;
ALTER TABLE pembelian ADD COLUMN dibatalkan_oleh  uuid REFERENCES pengguna(id);
ALTER TABLE pembelian ADD COLUMN dibatalkan_pada  timestamptz;

-- Berapa yang sudah benar-benar tiba dari baris pesanan ini.
ALTER TABLE pembelian_baris ADD COLUMN qty_diterima       numeric(18,3) NOT NULL DEFAULT 0;
ALTER TABLE pembelian_baris ADD COLUMN qty_dasar_diterima numeric(18,3) NOT NULL DEFAULT 0;

-- Pesanan yang sudah berstatus Diterima sebelum berkas ini dijalankan
-- memang diterima penuh -- itulah satu-satunya cara yang dulu tersedia.
UPDATE pembelian_baris pb
   SET qty_diterima = pb.qty, qty_dasar_diterima = pb.qty_dasar
  FROM pembelian p
 WHERE p.id = pb.pembelian_id AND p.status = 'Diterima';

CREATE TABLE penerimaan (
    id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor             varchar(30)  NOT NULL UNIQUE,
    cabang_id         uuid         NOT NULL REFERENCES cabang(id),
    pembelian_id      uuid         NOT NULL REFERENCES pembelian(id) ON DELETE CASCADE,
    tanggal           date         NOT NULL DEFAULT current_date,
    -- nomor surat jalan pemasok, supaya penerimaan bisa dicocokkan dengan
    -- kertas yang dibawa sopir saat barangnya diantar
    nomor_surat_jalan varchar(60),
    total             numeric(18,2) NOT NULL DEFAULT 0,
    catatan           text,
    dibuat_oleh       uuid REFERENCES pengguna(id),
    dibuat_pada       timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_penerimaan_pembelian ON penerimaan(pembelian_id);

CREATE TABLE penerimaan_baris (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    penerimaan_id       uuid          NOT NULL REFERENCES penerimaan(id) ON DELETE CASCADE,
    pembelian_baris_id  uuid          NOT NULL REFERENCES pembelian_baris(id),
    produk_id           uuid          NOT NULL REFERENCES produk(id),
    satuan_nama         varchar(20)   NOT NULL,
    faktor              numeric(18,4) NOT NULL,
    qty                 numeric(18,3) NOT NULL CHECK (qty > 0),
    qty_dasar           numeric(18,3) NOT NULL,
    harga_satuan        numeric(18,2) NOT NULL,
    subtotal            numeric(18,2) NOT NULL,
    batch_kode          varchar(60),
    kedaluwarsa         date
);
CREATE INDEX ix_penerimaan_baris_penerimaan ON penerimaan_baris(penerimaan_id);

-- Hutang sekarang lahir per penerimaan, bukan per pesanan: satu pesanan yang
-- datang tiga kali melahirkan tiga tagihan, masing-masing dengan jatuh
-- temponya sendiri terhitung dari tanggal barangnya tiba.
ALTER TABLE hutang DROP CONSTRAINT IF EXISTS hutang_pembelian_id_key;
ALTER TABLE hutang ADD COLUMN penerimaan_id uuid REFERENCES penerimaan(id) ON DELETE CASCADE;
CREATE UNIQUE INDEX ux_hutang_penerimaan ON hutang(penerimaan_id) WHERE penerimaan_id IS NOT NULL;
CREATE INDEX ix_hutang_pembelian ON hutang(pembelian_id);

-- ------------------------------------------------------------
-- 3. Surat jalan (pengiriman)
--
-- Nota membuktikan barang dijual; surat jalan membuktikan barang sampai.
-- Keduanya berbeda dan sering berjarak beberapa hari. Tanpa dokumen ini,
-- perselisihan "barang saya kurang satu dus" tidak punya kertas yang
-- ditandatangani siapa pun untuk ditengok kembali.
--
-- Pengiriman TIDAK menyentuh stok: barang sudah keluar saat nota dibuat di
-- kasir. Yang dicatat di sini adalah perpindahan tangan, bukan perpindahan
-- saldo -- kalau tidak, satu barang akan terhitung keluar dua kali.
-- ------------------------------------------------------------
CREATE TABLE pengiriman (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor               varchar(30)  NOT NULL UNIQUE,
    cabang_id           uuid         NOT NULL REFERENCES cabang(id),
    penjualan_id        uuid         NOT NULL REFERENCES penjualan(id) ON DELETE CASCADE,
    tanggal             date         NOT NULL DEFAULT current_date,
    status              varchar(20)  NOT NULL DEFAULT 'Disiapkan'
                        CHECK (status IN ('Disiapkan','Dikirim','Diterima','Batal')),
    alamat_kirim        text,
    sopir               varchar(120),
    kendaraan           varchar(60),
    catatan             text,

    dikirim_pada        timestamptz,
    diterima_pada       timestamptz,
    -- nama orang yang benar-benar menerima di tempat; sering bukan pemilik
    -- toko, jadi disimpan sebagai teks bebas dan bukan referensi pelanggan
    penerima            varchar(120),

    alasan_batal        text,
    dibatalkan_oleh     uuid REFERENCES pengguna(id),
    dibatalkan_pada     timestamptz,

    dibuat_oleh         uuid REFERENCES pengguna(id),
    dibuat_pada         timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_pengiriman_penjualan ON pengiriman(penjualan_id);
CREATE INDEX ix_pengiriman_cabang_tanggal ON pengiriman(cabang_id, tanggal);

CREATE TABLE pengiriman_baris (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    pengiriman_id       uuid          NOT NULL REFERENCES pengiriman(id) ON DELETE CASCADE,
    penjualan_baris_id  uuid          NOT NULL REFERENCES penjualan_baris(id),
    produk_id           uuid          NOT NULL REFERENCES produk(id),
    satuan_nama         varchar(20)   NOT NULL,
    faktor              numeric(18,4) NOT NULL,
    qty                 numeric(18,3) NOT NULL CHECK (qty > 0),
    qty_dasar           numeric(18,3) NOT NULL
);
CREATE INDEX ix_pengiriman_baris_pengiriman ON pengiriman_baris(pengiriman_id);
