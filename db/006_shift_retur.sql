-- ============================================================
-- GROSIRA - Shift kasir (serah terima kas) dan retur
-- Jalankan: psql -U postgres -d grosira -f 006_shift_retur.sql
--
-- Dua hal yang ditambahkan berkas ini:
--   1. shift_kasir  - satu periode jaga seorang kasir, dari modal awal
--                     sampai uang di laci dihitung dan diserahkan.
--   2. retur        - barang yang kembali dari pelanggan (retur penjualan)
--                     dan barang yang dikembalikan ke pemasok (retur pembelian).
--
-- Nilai uang pada retur tidak pernah menghapus nota atau pesanan aslinya.
-- Nota tetap utuh sebagai bukti kejadian; retur dicatat sebagai dokumen
-- tersendiri yang mengoreksi stok, piutang/hutang, dan laba.
-- ============================================================

-- ------------------------------------------------------------
-- Shift kasir
-- ------------------------------------------------------------
CREATE TABLE shift_kasir (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor               varchar(30)  NOT NULL UNIQUE,
    cabang_id           uuid         NOT NULL REFERENCES cabang(id),
    pengguna_id         uuid         NOT NULL REFERENCES pengguna(id),
    dibuka_pada         timestamptz  NOT NULL DEFAULT now(),
    ditutup_pada        timestamptz,
    modal_awal          numeric(18,2) NOT NULL DEFAULT 0,

    -- Diisi saat shift ditutup. kas_sistem adalah uang yang seharusnya ada
    -- di laci; kas_fisik adalah hasil hitungan tangan kasir.
    kas_sistem          numeric(18,2),
    kas_fisik           numeric(18,2),
    selisih             numeric(18,2),

    -- Cuplikan angka pada saat penutupan, supaya rekap lama tetap terbaca
    -- apa adanya walaupun nota lama kemudian diretur.
    jumlah_nota         int           NOT NULL DEFAULT 0,
    penjualan_tunai     numeric(18,2) NOT NULL DEFAULT 0,
    penjualan_nontunai  numeric(18,2) NOT NULL DEFAULT 0,
    penjualan_tempo     numeric(18,2) NOT NULL DEFAULT 0,
    setoran_piutang     numeric(18,2) NOT NULL DEFAULT 0,   -- pelunasan piutang tunai
    retur_tunai         numeric(18,2) NOT NULL DEFAULT 0,   -- uang keluar untuk retur

    catatan_buka        text,
    catatan_tutup       text,
    ditutup_oleh        uuid REFERENCES pengguna(id),
    status              varchar(20)  NOT NULL DEFAULT 'Terbuka'
                        CHECK (status IN ('Terbuka','Ditutup'))
);

-- Satu kasir hanya boleh punya satu shift terbuka pada satu waktu.
CREATE UNIQUE INDEX ux_shift_terbuka ON shift_kasir(pengguna_id) WHERE status = 'Terbuka';
CREATE INDEX ix_shift_cabang_waktu ON shift_kasir(cabang_id, dibuka_pada);

-- Nota menempel ke shift yang sedang terbuka saat nota disimpan.
-- Boleh NULL: nota yang dibuat tanpa shift terbuka tetap tersimpan,
-- dan tetap ikut terhitung saat penutupan lewat rentang waktu kasirnya.
ALTER TABLE penjualan ADD COLUMN shift_id uuid REFERENCES shift_kasir(id);
CREATE INDEX ix_penjualan_shift ON penjualan(shift_id);

-- ------------------------------------------------------------
-- Retur penjualan: barang kembali dari pelanggan
-- ------------------------------------------------------------
CREATE TABLE retur_penjualan (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor               varchar(30)  NOT NULL UNIQUE,
    cabang_id           uuid         NOT NULL REFERENCES cabang(id),
    penjualan_id        uuid         NOT NULL REFERENCES penjualan(id) ON DELETE CASCADE,
    shift_id            uuid REFERENCES shift_kasir(id),
    waktu               timestamptz  NOT NULL DEFAULT now(),
    alasan              text,

    total               numeric(18,2) NOT NULL DEFAULT 0,   -- nilai jual barang yang kembali
    hpp_total           numeric(18,2) NOT NULL DEFAULT 0,
    laba_koreksi        numeric(18,2) NOT NULL DEFAULT 0,   -- laba yang dibatalkan retur ini

    -- Ke mana uangnya. Nota tempo mengurangi piutang lebih dulu;
    -- sisanya (atau seluruhnya, untuk nota tunai) dikembalikan sebagai uang.
    mengurangi_piutang  numeric(18,2) NOT NULL DEFAULT 0,
    dikembalikan_tunai  numeric(18,2) NOT NULL DEFAULT 0,

    dibuat_oleh         uuid REFERENCES pengguna(id),
    dibuat_pada         timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_retur_penjualan_nota ON retur_penjualan(penjualan_id);
CREATE INDEX ix_retur_penjualan_waktu ON retur_penjualan(cabang_id, waktu);

CREATE TABLE retur_penjualan_baris (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    retur_id            uuid          NOT NULL REFERENCES retur_penjualan(id) ON DELETE CASCADE,
    penjualan_baris_id  uuid          NOT NULL REFERENCES penjualan_baris(id),
    produk_id           uuid          NOT NULL REFERENCES produk(id),
    satuan_nama         varchar(20)   NOT NULL,
    faktor              numeric(18,4) NOT NULL,
    qty                 numeric(18,3) NOT NULL CHECK (qty > 0),
    qty_dasar           numeric(18,3) NOT NULL,
    harga_satuan        numeric(18,2) NOT NULL,
    subtotal            numeric(18,2) NOT NULL,
    -- Harga pokok diambil dari baris nota aslinya, bukan harga pokok hari ini,
    -- supaya barang masuk kembali dengan nilai yang sama saat ia keluar.
    hpp_dasar           numeric(18,4) NOT NULL DEFAULT 0,
    laba_koreksi        numeric(18,2) NOT NULL DEFAULT 0
);
CREATE INDEX ix_retur_penjualan_baris_retur ON retur_penjualan_baris(retur_id);
CREATE INDEX ix_retur_penjualan_baris_asal ON retur_penjualan_baris(penjualan_baris_id);
CREATE INDEX ix_retur_penjualan_baris_produk ON retur_penjualan_baris(produk_id);

-- ------------------------------------------------------------
-- Retur pembelian: barang dikembalikan ke pemasok
-- ------------------------------------------------------------
CREATE TABLE retur_pembelian (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor               varchar(30)  NOT NULL UNIQUE,
    cabang_id           uuid         NOT NULL REFERENCES cabang(id),
    pembelian_id        uuid         NOT NULL REFERENCES pembelian(id) ON DELETE CASCADE,
    pemasok_id          uuid         NOT NULL REFERENCES pemasok(id),
    tanggal             date         NOT NULL DEFAULT current_date,
    alasan              text,

    total               numeric(18,2) NOT NULL DEFAULT 0,
    -- Barang yang dikembalikan mengurangi kewajiban bayar ke pemasok.
    mengurangi_hutang   numeric(18,2) NOT NULL DEFAULT 0,

    dibuat_oleh         uuid REFERENCES pengguna(id),
    dibuat_pada         timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_retur_pembelian_pesanan ON retur_pembelian(pembelian_id);
CREATE INDEX ix_retur_pembelian_tanggal ON retur_pembelian(cabang_id, tanggal);

CREATE TABLE retur_pembelian_baris (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    retur_id            uuid          NOT NULL REFERENCES retur_pembelian(id) ON DELETE CASCADE,
    pembelian_baris_id  uuid          NOT NULL REFERENCES pembelian_baris(id),
    produk_id           uuid          NOT NULL REFERENCES produk(id),
    satuan_nama         varchar(20)   NOT NULL,
    faktor              numeric(18,4) NOT NULL,
    qty                 numeric(18,3) NOT NULL CHECK (qty > 0),
    qty_dasar           numeric(18,3) NOT NULL,
    harga_satuan        numeric(18,2) NOT NULL,
    subtotal            numeric(18,2) NOT NULL
);
CREATE INDEX ix_retur_pembelian_baris_retur ON retur_pembelian_baris(retur_id);
CREATE INDEX ix_retur_pembelian_baris_asal ON retur_pembelian_baris(pembelian_baris_id);

-- ------------------------------------------------------------
-- Tampilan bantu: berapa yang sudah diretur dari tiap baris dokumen.
-- Dipakai untuk membatasi kuantitas retur agar tidak melebihi yang keluar.
-- ------------------------------------------------------------
CREATE VIEW v_retur_penjualan_baris AS
SELECT  penjualan_baris_id,
        sum(qty)       AS qty_diretur,
        sum(qty_dasar) AS qty_dasar_diretur
FROM retur_penjualan_baris
GROUP BY penjualan_baris_id;

CREATE VIEW v_retur_pembelian_baris AS
SELECT  pembelian_baris_id,
        sum(qty)       AS qty_diretur,
        sum(qty_dasar) AS qty_dasar_diretur
FROM retur_pembelian_baris
GROUP BY pembelian_baris_id;
