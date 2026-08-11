-- ============================================================
-- GROSIRA - Hutang dagang ke pemasok (sisi uang keluar)
-- Cerminan modul piutang: hutang lahir saat barang diterima.
-- Jalankan: psql -U postgres -d grosira -f 004_hutang.sql
-- ============================================================

CREATE TABLE hutang (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    pemasok_id      uuid NOT NULL REFERENCES pemasok(id),
    pembelian_id    uuid NOT NULL REFERENCES pembelian(id) ON DELETE CASCADE,
    tanggal         date NOT NULL DEFAULT current_date,
    jatuh_tempo     date NOT NULL,
    jumlah          numeric(18,2) NOT NULL,
    terbayar        numeric(18,2) NOT NULL DEFAULT 0,
    status          varchar(20) NOT NULL DEFAULT 'Terbuka'
                    CHECK (status IN ('Terbuka','Lunas','Batal')),
    -- satu pesanan pembelian hanya boleh melahirkan satu hutang
    UNIQUE (pembelian_id)
);
CREATE INDEX ix_hutang_pemasok ON hutang(pemasok_id, status);
CREATE INDEX ix_hutang_tempo ON hutang(jatuh_tempo) WHERE status = 'Terbuka';

CREATE TABLE hutang_pembayaran (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    hutang_id       uuid NOT NULL REFERENCES hutang(id) ON DELETE CASCADE,
    tanggal         date NOT NULL DEFAULT current_date,
    jumlah          numeric(18,2) NOT NULL CHECK (jumlah > 0),
    metode          varchar(20) NOT NULL DEFAULT 'Tunai',
    catatan         text,
    dicatat_oleh    uuid REFERENCES pengguna(id),
    dibuat_pada     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_hutang_pembayaran_hutang ON hutang_pembayaran(hutang_id);

CREATE VIEW v_umur_hutang AS
SELECT  h.id,
        h.pemasok_id,
        pm.nama                         AS pemasok,
        pm.telepon,
        h.jatuh_tempo,
        (h.jumlah - h.terbayar)         AS sisa,
        (current_date - h.jatuh_tempo)  AS hari_lewat,
        CASE
            WHEN current_date <= h.jatuh_tempo THEN 'Belum jatuh tempo'
            WHEN current_date - h.jatuh_tempo <= 30 THEN '1-30 hari'
            WHEN current_date - h.jatuh_tempo <= 60 THEN '31-60 hari'
            WHEN current_date - h.jatuh_tempo <= 90 THEN '61-90 hari'
            ELSE '>90 hari'
        END AS ember
FROM hutang h
JOIN pemasok pm ON pm.id = h.pemasok_id
WHERE h.status = 'Terbuka' AND (h.jumlah - h.terbayar) > 0;
