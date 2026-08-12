-- ============================================================
-- GROSIRA - Mutasi kas di luar penjualan & pembatalan nota
-- Jalankan: psql -U postgres -d grosira -f 007_kas_batal_pengguna.sql
--
-- Dua lubang yang ditambal berkas ini:
--
--   1. Uang keluar-masuk laci yang bukan berasal dari penjualan — beli galon,
--      bayar parkir, kasbon karyawan, setoran ke pemilik. Tanpa pencatatan ini,
--      setiap pengeluaran semacam itu muncul sebagai selisih kurang saat tutup
--      shift, seolah kasirnya yang salah hitung.
--
--   2. Pembatalan nota. Kolom status penjualan sejak awal mengizinkan nilai
--      'Batal', tapi belum ada yang menuliskannya — sehingga nota salah ketik
--      hanya bisa dikoreksi lewat retur. Keduanya berbeda: retur berarti barang
--      benar-benar kembali ke rak, pembatalan berarti transaksinya tidak pernah
--      terjadi. Mencampurnya membuat laporan retur ikut kotor.
-- ============================================================

-- ------------------------------------------------------------
-- Mutasi kas laci di luar penjualan
-- ------------------------------------------------------------
CREATE TABLE kas_mutasi (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    nomor           varchar(30)  NOT NULL UNIQUE,
    cabang_id       uuid         NOT NULL REFERENCES cabang(id),
    shift_id        uuid REFERENCES shift_kasir(id),
    waktu           timestamptz  NOT NULL DEFAULT now(),

    jenis           varchar(10)  NOT NULL CHECK (jenis IN ('Masuk','Keluar')),
    -- Kategori dibuat terbatas supaya rekapnya bisa dibaca; 'Lainnya' menampung
    -- yang tidak masuk mana pun, dengan keterangan sebagai penjelasnya.
    kategori        varchar(30)  NOT NULL
                    CHECK (kategori IN ('Operasional','Kasbon','Setoran','Modal','Lainnya')),
    jumlah          numeric(18,2) NOT NULL CHECK (jumlah > 0),
    keterangan      text         NOT NULL,

    dicatat_oleh    uuid REFERENCES pengguna(id),
    dibuat_pada     timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX ix_kas_mutasi_shift ON kas_mutasi(shift_id);
CREATE INDEX ix_kas_mutasi_waktu ON kas_mutasi(cabang_id, waktu);

-- Cuplikan mutasi kas pada saat shift ditutup, sejalan dengan kolom cuplikan
-- lain yang sudah ada di tabel ini.
ALTER TABLE shift_kasir ADD COLUMN kas_masuk  numeric(18,2) NOT NULL DEFAULT 0;
ALTER TABLE shift_kasir ADD COLUMN kas_keluar numeric(18,2) NOT NULL DEFAULT 0;

-- ------------------------------------------------------------
-- Pembatalan nota
-- ------------------------------------------------------------
-- Nota yang dibatalkan tetap tersimpan beserta seluruh barisnya. Yang berubah
-- hanya statusnya, ditambah jejak siapa yang membatalkan dan alasannya —
-- karena pembatalan adalah titik paling gampang dipakai untuk kebocoran.
ALTER TABLE penjualan ADD COLUMN alasan_batal    text;
ALTER TABLE penjualan ADD COLUMN dibatalkan_oleh uuid REFERENCES pengguna(id);
ALTER TABLE penjualan ADD COLUMN dibatalkan_pada timestamptz;

CREATE INDEX ix_penjualan_status ON penjualan(cabang_id, status);
