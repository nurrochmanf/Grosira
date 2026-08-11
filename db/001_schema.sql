-- ============================================================
-- GROSIRA - Skema basis data PostgreSQL
-- Jalankan: psql -U postgres -d grosira -f 001_schema.sql
-- ============================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ------------------------------------------------------------
-- Organisasi & pengguna
-- ------------------------------------------------------------
CREATE TABLE cabang (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    kode            varchar(20)  NOT NULL UNIQUE,
    nama            varchar(120) NOT NULL,
    alamat          text,
    aktif           boolean      NOT NULL DEFAULT true,
    dibuat_pada     timestamptz  NOT NULL DEFAULT now()
);

CREATE TABLE pengguna (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    cabang_id       uuid         NOT NULL REFERENCES cabang(id),
    nama            varchar(120) NOT NULL,
    username        varchar(60)  NOT NULL UNIQUE,
    password_hash   varchar(255) NOT NULL,
    peran           varchar(20)  NOT NULL CHECK (peran IN ('Pemilik','Kasir','Gudang','Admin')),
    aktif           boolean      NOT NULL DEFAULT true,
    dibuat_pada     timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_pengguna_cabang ON pengguna(cabang_id);

-- ------------------------------------------------------------
-- Master barang & satuan
-- ------------------------------------------------------------
CREATE TABLE kategori (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nama            varchar(80) NOT NULL UNIQUE
);

CREATE TABLE produk (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    kode                varchar(40)  NOT NULL UNIQUE,
    barcode             varchar(60),
    nama                varchar(160) NOT NULL,
    kategori_id         uuid REFERENCES kategori(id),
    satuan_dasar        varchar(20)  NOT NULL DEFAULT 'pcs',
    -- harga & biaya selalu disimpan per SATUAN DASAR
    harga_pokok_rata    numeric(18,4) NOT NULL DEFAULT 0,
    harga_jual_dasar    numeric(18,2) NOT NULL DEFAULT 0,
    harga_minimum       numeric(18,2) NOT NULL DEFAULT 0,  -- kunci harga minimum
    titik_pesan_ulang   numeric(18,3) NOT NULL DEFAULT 0,  -- dalam satuan dasar
    pakai_batch         boolean      NOT NULL DEFAULT false,
    aktif               boolean      NOT NULL DEFAULT true,
    dibuat_pada         timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_produk_nama ON produk(lower(nama));
CREATE INDEX ix_produk_barcode ON produk(barcode);

-- pcs / lusin / dus : faktor konversi ke satuan dasar
CREATE TABLE produk_satuan (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    produk_id       uuid         NOT NULL REFERENCES produk(id) ON DELETE CASCADE,
    nama            varchar(20)  NOT NULL,
    faktor          numeric(18,4) NOT NULL CHECK (faktor > 0),
    barcode         varchar(60),
    urutan          int          NOT NULL DEFAULT 0,
    UNIQUE (produk_id, nama)
);

-- ------------------------------------------------------------
-- Pelanggan, level harga, harga bertingkat
-- ------------------------------------------------------------
CREATE TABLE level_harga (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nama            varchar(40) NOT NULL UNIQUE,   -- Eceran / Grosir / Agen
    urutan          int         NOT NULL DEFAULT 0
);

CREATE TABLE pelanggan (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    kode            varchar(40)  NOT NULL UNIQUE,
    nama            varchar(160) NOT NULL,
    telepon         varchar(40),
    alamat          text,
    level_harga_id  uuid REFERENCES level_harga(id),
    limit_kredit    numeric(18,2) NOT NULL DEFAULT 0,
    tempo_hari      int           NOT NULL DEFAULT 0,
    aktif           boolean       NOT NULL DEFAULT true,
    dibuat_pada     timestamptz   NOT NULL DEFAULT now()
);
CREATE INDEX ix_pelanggan_nama ON pelanggan(lower(nama));

-- Aturan harga: makin spesifik makin diutamakan.
-- level_harga_id NULL  = berlaku untuk semua level
-- pelanggan_id   NULL  = bukan harga khusus pelanggan
CREATE TABLE aturan_harga (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    produk_id       uuid          NOT NULL REFERENCES produk(id) ON DELETE CASCADE,
    level_harga_id  uuid REFERENCES level_harga(id),
    pelanggan_id    uuid REFERENCES pelanggan(id) ON DELETE CASCADE,
    qty_min_dasar   numeric(18,3) NOT NULL DEFAULT 0,   -- rentang kuantitas (satuan dasar)
    harga_dasar     numeric(18,2) NOT NULL,             -- harga per satuan dasar
    berlaku_mulai   date,
    berlaku_sampai  date,
    aktif           boolean       NOT NULL DEFAULT true
);
CREATE INDEX ix_aturan_harga_produk ON aturan_harga(produk_id, aktif);

-- ------------------------------------------------------------
-- Pemasok & pembelian
-- ------------------------------------------------------------
CREATE TABLE pemasok (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    kode            varchar(40)  NOT NULL UNIQUE,
    nama            varchar(160) NOT NULL,
    telepon         varchar(40),
    alamat          text,
    tempo_hari      int NOT NULL DEFAULT 0,
    aktif           boolean NOT NULL DEFAULT true
);

CREATE TABLE pembelian (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor           varchar(30)  NOT NULL UNIQUE,
    cabang_id       uuid         NOT NULL REFERENCES cabang(id),
    pemasok_id      uuid         NOT NULL REFERENCES pemasok(id),
    tanggal         date         NOT NULL DEFAULT current_date,
    status          varchar(20)  NOT NULL DEFAULT 'Draft'
                    CHECK (status IN ('Draft','Dipesan','Diterima','Batal')),
    jatuh_tempo     date,
    total           numeric(18,2) NOT NULL DEFAULT 0,
    terbayar        numeric(18,2) NOT NULL DEFAULT 0,
    catatan         text,
    dibuat_oleh     uuid REFERENCES pengguna(id),
    dibuat_pada     timestamptz  NOT NULL DEFAULT now()
);

CREATE TABLE pembelian_baris (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    pembelian_id    uuid          NOT NULL REFERENCES pembelian(id) ON DELETE CASCADE,
    produk_id       uuid          NOT NULL REFERENCES produk(id),
    satuan_nama     varchar(20)   NOT NULL,
    faktor          numeric(18,4) NOT NULL,
    qty             numeric(18,3) NOT NULL,
    qty_dasar       numeric(18,3) NOT NULL,
    harga_satuan    numeric(18,2) NOT NULL,      -- per satuan yang dipilih
    subtotal        numeric(18,2) NOT NULL,
    batch_kode      varchar(60),
    kedaluwarsa     date
);
CREATE INDEX ix_pembelian_baris_pembelian ON pembelian_baris(pembelian_id);

-- ------------------------------------------------------------
-- Penjualan (kasir)
-- ------------------------------------------------------------
CREATE TABLE penjualan (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor               varchar(30)  NOT NULL UNIQUE,
    cabang_id           uuid         NOT NULL REFERENCES cabang(id),
    pelanggan_id        uuid REFERENCES pelanggan(id),
    kasir_id            uuid         NOT NULL REFERENCES pengguna(id),
    waktu               timestamptz  NOT NULL DEFAULT now(),
    metode_bayar        varchar(20)  NOT NULL
                        CHECK (metode_bayar IN ('Tunai','QRIS','Transfer','Tempo')),
    subtotal            numeric(18,2) NOT NULL DEFAULT 0,
    diskon              numeric(18,2) NOT NULL DEFAULT 0,
    total               numeric(18,2) NOT NULL DEFAULT 0,
    dibayar             numeric(18,2) NOT NULL DEFAULT 0,
    kembalian           numeric(18,2) NOT NULL DEFAULT 0,
    hpp_total           numeric(18,2) NOT NULL DEFAULT 0,
    laba_kotor          numeric(18,2) NOT NULL DEFAULT 0,
    jatuh_tempo         date,
    status              varchar(20)  NOT NULL DEFAULT 'Selesai'
                        CHECK (status IN ('Selesai','Batal')),
    -- id yang dibuat perangkat saat offline, untuk mencegah dobel kirim
    idempotency_key     varchar(80) UNIQUE,
    dibuat_pada         timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_penjualan_waktu ON penjualan(waktu);
CREATE INDEX ix_penjualan_pelanggan ON penjualan(pelanggan_id);

CREATE TABLE penjualan_baris (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    penjualan_id    uuid          NOT NULL REFERENCES penjualan(id) ON DELETE CASCADE,
    produk_id       uuid          NOT NULL REFERENCES produk(id),
    satuan_nama     varchar(20)   NOT NULL,
    faktor          numeric(18,4) NOT NULL,
    qty             numeric(18,3) NOT NULL,
    qty_dasar       numeric(18,3) NOT NULL,
    harga_satuan    numeric(18,2) NOT NULL,
    diskon_baris    numeric(18,2) NOT NULL DEFAULT 0,
    subtotal        numeric(18,2) NOT NULL,
    hpp_dasar       numeric(18,4) NOT NULL DEFAULT 0,
    laba_kotor      numeric(18,2) NOT NULL DEFAULT 0,
    sumber_harga    varchar(40)                     -- Aturan/Khusus/Dasar/Manual
);
CREATE INDEX ix_penjualan_baris_penjualan ON penjualan_baris(penjualan_id);
CREATE INDEX ix_penjualan_baris_produk ON penjualan_baris(produk_id);

-- ------------------------------------------------------------
-- Stok: saldo per cabang + kartu stok (buku besar pergerakan)
-- ------------------------------------------------------------
CREATE TABLE stok (
    cabang_id       uuid NOT NULL REFERENCES cabang(id),
    produk_id       uuid NOT NULL REFERENCES produk(id) ON DELETE CASCADE,
    qty_dasar       numeric(18,3) NOT NULL DEFAULT 0,
    diperbarui_pada timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (cabang_id, produk_id)
);

CREATE TABLE kartu_stok (
    id              bigserial PRIMARY KEY,
    cabang_id       uuid NOT NULL REFERENCES cabang(id),
    produk_id       uuid NOT NULL REFERENCES produk(id),
    waktu           timestamptz  NOT NULL DEFAULT now(),
    jenis           varchar(20)  NOT NULL
                    CHECK (jenis IN ('Pembelian','Penjualan','Retur','Opname','Transfer','Penyesuaian')),
    referensi_id    uuid,
    referensi_nomor varchar(30),
    qty_masuk       numeric(18,3) NOT NULL DEFAULT 0,
    qty_keluar      numeric(18,3) NOT NULL DEFAULT 0,
    saldo_dasar     numeric(18,3) NOT NULL,
    hpp_dasar       numeric(18,4) NOT NULL DEFAULT 0,
    catatan         text
);
CREATE INDEX ix_kartu_stok_produk ON kartu_stok(cabang_id, produk_id, waktu);

CREATE TABLE opname (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor           varchar(30) NOT NULL UNIQUE,
    cabang_id       uuid NOT NULL REFERENCES cabang(id),
    tanggal         date NOT NULL DEFAULT current_date,
    status          varchar(20) NOT NULL DEFAULT 'Draft' CHECK (status IN ('Draft','Selesai')),
    dibuat_oleh     uuid REFERENCES pengguna(id),
    dibuat_pada     timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE opname_baris (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    opname_id       uuid NOT NULL REFERENCES opname(id) ON DELETE CASCADE,
    produk_id       uuid NOT NULL REFERENCES produk(id),
    qty_sistem      numeric(18,3) NOT NULL,
    qty_fisik       numeric(18,3) NOT NULL,
    selisih         numeric(18,3) NOT NULL,
    nilai_selisih   numeric(18,2) NOT NULL DEFAULT 0
);

-- ------------------------------------------------------------
-- Piutang pelanggan
-- ------------------------------------------------------------
CREATE TABLE piutang (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    pelanggan_id    uuid NOT NULL REFERENCES pelanggan(id),
    penjualan_id    uuid NOT NULL REFERENCES penjualan(id) ON DELETE CASCADE,
    tanggal         date NOT NULL DEFAULT current_date,
    jatuh_tempo     date NOT NULL,
    jumlah          numeric(18,2) NOT NULL,
    terbayar        numeric(18,2) NOT NULL DEFAULT 0,
    status          varchar(20) NOT NULL DEFAULT 'Terbuka'
                    CHECK (status IN ('Terbuka','Lunas','Batal'))
);
CREATE INDEX ix_piutang_pelanggan ON piutang(pelanggan_id, status);
CREATE INDEX ix_piutang_tempo ON piutang(jatuh_tempo) WHERE status = 'Terbuka';

CREATE TABLE piutang_pembayaran (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    piutang_id      uuid NOT NULL REFERENCES piutang(id) ON DELETE CASCADE,
    tanggal         date NOT NULL DEFAULT current_date,
    jumlah          numeric(18,2) NOT NULL CHECK (jumlah > 0),
    metode          varchar(20) NOT NULL DEFAULT 'Tunai',
    catatan         text,
    dicatat_oleh    uuid REFERENCES pengguna(id),
    dibuat_pada     timestamptz NOT NULL DEFAULT now()
);

-- ------------------------------------------------------------
-- Penomoran dokumen (aman untuk akses bersamaan)
-- ------------------------------------------------------------
CREATE TABLE penomoran (
    prefiks         varchar(10) NOT NULL,
    periode         varchar(6)  NOT NULL,   -- YYYYMM
    urutan          bigint      NOT NULL DEFAULT 0,
    PRIMARY KEY (prefiks, periode)
);

CREATE OR REPLACE FUNCTION nomor_berikutnya(p_prefiks varchar, p_periode varchar)
RETURNS varchar AS $$
DECLARE v_urutan bigint;
BEGIN
    INSERT INTO penomoran(prefiks, periode, urutan) VALUES (p_prefiks, p_periode, 1)
    ON CONFLICT (prefiks, periode) DO UPDATE SET urutan = penomoran.urutan + 1
    RETURNING urutan INTO v_urutan;
    RETURN p_prefiks || '/' || p_periode || '/' || lpad(v_urutan::text, 5, '0');
END;
$$ LANGUAGE plpgsql;

-- ------------------------------------------------------------
-- Tampilan bantu untuk laporan
-- ------------------------------------------------------------
CREATE VIEW v_umur_piutang AS
SELECT  p.id,
        p.pelanggan_id,
        pl.nama                         AS pelanggan,
        pl.telepon,
        p.jatuh_tempo,
        (p.jumlah - p.terbayar)         AS sisa,
        (current_date - p.jatuh_tempo)  AS hari_lewat,
        CASE
            WHEN current_date <= p.jatuh_tempo THEN 'Belum jatuh tempo'
            WHEN current_date - p.jatuh_tempo <= 30 THEN '1-30 hari'
            WHEN current_date - p.jatuh_tempo <= 60 THEN '31-60 hari'
            WHEN current_date - p.jatuh_tempo <= 90 THEN '61-90 hari'
            ELSE '>90 hari'
        END AS ember
FROM piutang p
JOIN pelanggan pl ON pl.id = p.pelanggan_id
WHERE p.status = 'Terbuka' AND (p.jumlah - p.terbayar) > 0;

CREATE VIEW v_stok_menipis AS
SELECT  s.cabang_id, s.produk_id, pr.kode, pr.nama,
        s.qty_dasar, pr.titik_pesan_ulang, pr.satuan_dasar
FROM stok s
JOIN produk pr ON pr.id = s.produk_id
WHERE pr.aktif AND pr.titik_pesan_ulang > 0 AND s.qty_dasar <= pr.titik_pesan_ulang;
