-- ============================================================
-- GROSIRA - Master data gudang (lokasi penyimpanan di bawah cabang)
-- Stok tetap dihitung per cabang; gudang murni data referensi tahap ini.
-- Jalankan: psql -U postgres -d grosira -f 003_gudang.sql
-- ============================================================

CREATE TABLE gudang (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    cabang_id       uuid NOT NULL REFERENCES cabang(id),
    kode            varchar(20)  NOT NULL UNIQUE,
    nama            varchar(120) NOT NULL,
    alamat          text,
    aktif           boolean      NOT NULL DEFAULT true,
    dibuat_pada     timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_gudang_cabang ON gudang(cabang_id);
