-- ============================================================
-- GROSIRA - Seed data lengkap untuk demo & pengujian
--
-- PERINGATAN: berkas ini MENGOSONGKAN seluruh data master dan transaksi
-- (kecuali cabang, pengguna, dan level harga) lalu mengisinya kembali.
-- Jangan dijalankan di basis data yang sudah dipakai toko sungguhan.
--
-- Isi: 60 barang, 55 pelanggan, 55 pemasok, 8 gudang, aturan harga
-- bertingkat, 60 pesanan pembelian, dan 130 nota penjualan.
--
-- Transaksi dibuat berurutan menurut waktu supaya kartu stok, saldo,
-- dan harga pokok rata-rata bergerak tetap masuk akal bila ditelusuri.
--
-- Jalankan: psql -U postgres -d grosira -f 005_seed_lengkap.sql
-- ============================================================

BEGIN;

SELECT setseed(0.42);

TRUNCATE retur_penjualan_baris, retur_penjualan,
         retur_pembelian_baris, retur_pembelian, kas_mutasi, shift_kasir,
         hutang_pembayaran, hutang, piutang_pembayaran, piutang,
         penjualan_baris, penjualan, pembelian_baris, pembelian,
         opname_baris, opname, kartu_stok, stok, aturan_harga,
         produk_satuan, produk, pelanggan, pemasok, gudang, kategori,
         penomoran
    RESTART IDENTITY CASCADE;

-- ------------------------------------------------------------
-- Kategori
-- ------------------------------------------------------------
INSERT INTO kategori(nama) VALUES
    ('Sembako'), ('Minuman'), ('Kebersihan'), ('Makanan Ringan'),
    ('Bumbu Dapur'), ('Perawatan Diri'), ('Makanan Kaleng'), ('Perlengkapan Rumah');

-- ------------------------------------------------------------
-- Barang + satuan/konversi
--   sd = satuan dasar, st/ft = satuan tengah + faktor, sb/fb = satuan besar + faktor
-- ------------------------------------------------------------
CREATE TEMP TABLE tmp_produk (
    urut serial, kode varchar, nama varchar, kat varchar,
    sd varchar, st varchar, ft numeric, sb varchar, fb numeric,
    hpp numeric, jual numeric, minim numeric, tpu numeric, stok_awal numeric
) ON COMMIT DROP;

INSERT INTO tmp_produk(kode, nama, kat, sd, st, ft, sb, fb, hpp, jual, minim, tpu, stok_awal) VALUES
-- Sembako
('BRS-PRM','Beras premium 5 kg','Sembako','sak',NULL,NULL,NULL,NULL,62000,68000,65000,20,180),
('BRS-MDM','Beras medium 5 kg','Sembako','sak',NULL,NULL,NULL,NULL,54000,59000,56500,20,220),
('GLA-50','Gula pasir 50 kg','Sembako','sak',NULL,NULL,NULL,NULL,620000,675000,640000,10,60),
('GLA-1K','Gula pasir 1 kg','Sembako','pcs','pak',10,'karung',50,13500,15500,14200,60,600),
('MYK-2L','Minyak goreng 2 L','Sembako','pcs','lusin',12,'dus',36,37000,39000,38000,240,900),
('MYK-1L','Minyak goreng 1 L','Sembako','pcs','lusin',12,'dus',24,19000,21000,20000,240,720),
('TPG-TRG','Tepung terigu 1 kg','Sembako','pcs','pak',10,'karung',40,10500,12000,11200,120,560),
('TPG-BRS','Tepung beras 500 g','Sembako','pcs','pak',10,'dus',60,6200,7500,6900,120,420),
('TLR-KG','Telur ayam per kg','Sembako','kg',NULL,NULL,'peti',15,26000,29000,27500,60,240),
('GRM-500','Garam dapur 500 g','Sembako','pcs','pak',12,'dus',96,2800,3500,3100,200,960),
('MIE-GRG','Mie instan goreng','Sembako','pcs','pak',5,'dus',40,2750,3200,2950,400,1600),
('MIE-KUA','Mie instan kuah','Sembako','pcs','pak',5,'dus',40,2650,3100,2850,400,1600),
('KCP-MNS','Kecap manis 600 ml','Sembako','botol','lusin',12,'dus',24,17500,20000,18700,120,480),
('SUS-KTL','Susu kental manis','Sembako','kaleng','lusin',12,'dus',48,10500,12500,11400,120,576),
('MRG-200','Margarin 200 g','Sembako','pcs','lusin',12,'dus',48,7800,9500,8600,120,480),
-- Minuman
('KOP-SCH','Kopi sachet','Minuman','pcs','renceng',12,'dus',600,1250,1600,1400,2000,7200),
('KOP-BBK','Kopi bubuk 165 g','Minuman','bungkus','pak',10,'dus',60,11500,14000,12700,120,600),
('TEH-CLP','Teh celup isi 25','Minuman','kotak','lusin',12,'dus',48,6800,8500,7600,120,576),
('TEH-BTL','Teh botol 350 ml','Minuman','botol','krat',24,'dus',48,3400,4500,3900,240,960),
('AIR-600','Air mineral 600 ml','Minuman','botol','krat',24,'dus',48,2100,3000,2500,480,1920),
('AIR-GLN','Air mineral galon','Minuman','galon',NULL,NULL,NULL,NULL,17000,20000,18500,30,120),
('SRP-MRJ','Sirup marjan 460 ml','Minuman','botol','lusin',12,'dus',24,17000,21000,19000,60,288),
('SUS-UHT','Susu UHT 1 L','Minuman','kotak','lusin',12,'dus',24,16500,19500,17800,120,480),
('SUS-BBK','Susu bubuk 400 g','Minuman','bungkus','lusin',12,'dus',24,42000,48000,45000,60,288),
('MNM-SDA','Minuman soda 390 ml','Minuman','botol','krat',24,'dus',48,4200,5500,4900,240,960),
('ENR-DRK','Minuman energi sachet','Minuman','pcs','renceng',10,'dus',300,1600,2200,1900,900,3000),
-- Kebersihan
('SBN-BTG','Sabun batang','Kebersihan','pcs','lusin',12,'dus',72,3200,4000,3600,1000,4320),
('SBN-CAI','Sabun cair 250 ml','Kebersihan','botol','lusin',12,'dus',48,14500,17500,16000,120,576),
('DTG-1KG','Deterjen bubuk 1 kg','Kebersihan','bungkus','pak',6,'dus',24,18500,22000,20200,120,432),
('DTG-SCH','Deterjen sachet','Kebersihan','pcs','renceng',12,'dus',480,1100,1500,1300,1500,5760),
('PBS-LNT','Pembersih lantai 800 ml','Kebersihan','botol','lusin',12,'dus',24,15500,19000,17200,120,432),
('PMT-PRN','Pembersih piring 800 ml','Kebersihan','botol','lusin',12,'dus',24,13500,16500,15000,120,432),
('PMT-KMR','Pembersih kamar mandi','Kebersihan','botol','lusin',12,'dus',24,16500,20000,18200,60,288),
('PLC-BJU','Pelicin pakaian 900 ml','Kebersihan','botol','lusin',12,'dus',24,14000,17000,15500,60,288),
('PMU-BJU','Pemutih pakaian 1 L','Kebersihan','botol','lusin',12,'dus',24,11500,14000,12800,60,288),
('KRS-SPN','Spons cuci piring','Kebersihan','pcs','lusin',12,'dus',144,2200,3000,2600,240,1728),
-- Makanan Ringan
('BSK-KLG','Biskuit kaleng 650 g','Makanan Ringan','kaleng',NULL,NULL,'dus',6,54000,62000,58000,30,180),
('BSK-RLL','Biskuit roll 120 g','Makanan Ringan','bungkus','lusin',12,'dus',48,7200,9000,8100,120,576),
('WFR-CKL','Wafer coklat 100 g','Makanan Ringan','bungkus','lusin',12,'dus',60,5800,7500,6600,120,720),
('KRP-KTG','Keripik kentang 68 g','Makanan Ringan','bungkus','lusin',12,'dus',48,9500,12000,10800,120,576),
('KRP-SNG','Keripik singkong 200 g','Makanan Ringan','bungkus','pak',10,'dus',50,8500,11000,9800,120,500),
('PRM-MNT','Permen mint','Makanan Ringan','pcs','renceng',20,'dus',400,650,1000,850,2000,4000),
('CKL-BTG','Coklat batang 40 g','Makanan Ringan','pcs','lusin',12,'dus',144,4200,5500,4900,240,1728),
('KCG-GRG','Kacang goreng 200 g','Makanan Ringan','bungkus','lusin',12,'dus',48,8800,11000,10000,120,576),
-- Bumbu Dapur
('BMB-PNY','Penyedap rasa sachet','Bumbu Dapur','pcs','renceng',12,'dus',600,550,800,680,2000,7200),
('BMB-MRC','Merica bubuk sachet','Bumbu Dapur','pcs','renceng',12,'dus',480,900,1300,1100,1200,5760),
('BMB-KTB','Ketumbar bubuk sachet','Bumbu Dapur','pcs','renceng',12,'dus',480,850,1200,1050,1200,5760),
('SAU-SMB','Saus sambal 340 ml','Bumbu Dapur','botol','lusin',12,'dus',24,12500,15000,13800,120,432),
('SAU-TMT','Saus tomat 340 ml','Bumbu Dapur','botol','lusin',12,'dus',24,11500,14000,12800,120,432),
('BMB-RCK','Bumbu racik sachet','Bumbu Dapur','pcs','renceng',12,'dus',360,1350,1800,1600,900,4320),
('CKA-BTL','Cuka masak 300 ml','Bumbu Dapur','botol','lusin',12,'dus',48,4500,6000,5300,120,576),
-- Perawatan Diri
('SMP-SCH','Sampo sachet','Perawatan Diri','pcs','renceng',12,'dus',480,900,1300,1100,1500,5760),
('SMP-BTL','Sampo botol 340 ml','Perawatan Diri','botol','lusin',12,'dus',24,32000,38000,35000,60,288),
('PST-GGI','Pasta gigi 190 g','Perawatan Diri','pcs','lusin',12,'dus',72,14500,17500,16000,120,864),
('SKT-GGI','Sikat gigi','Perawatan Diri','pcs','lusin',12,'dus',144,5500,7500,6600,240,1728),
('PBL-WNT','Pembalut isi 10','Perawatan Diri','bungkus','lusin',12,'dus',48,11500,14000,12800,120,576),
('PPK-BYI','Popok bayi isi 20','Perawatan Diri','bungkus',NULL,NULL,'dus',8,42000,49000,45500,40,240),
('MNY-KYP','Minyak kayu putih 60 ml','Perawatan Diri','botol','lusin',12,'dus',48,17500,21000,19200,60,288),
-- Makanan Kaleng & Perlengkapan
('SRD-KLG','Sarden kaleng 425 g','Makanan Kaleng','kaleng','lusin',12,'dus',24,17500,21000,19200,120,480),
('KRN-KLG','Kornet kaleng 340 g','Makanan Kaleng','kaleng','lusin',12,'dus',24,28000,33000,30500,60,288),
('TIS-GLG','Tisu gulung isi 4','Perlengkapan Rumah','pak','lusin',12,'dus',48,13500,16500,15000,120,576),
('TIS-KTK','Tisu kotak 250 lembar','Perlengkapan Rumah','kotak','lusin',12,'dus',48,11500,14000,12800,120,576),
('KTG-PLS','Kantong plastik per pak','Perlengkapan Rumah','pak','lusin',12,'dus',120,8500,11000,9800,240,1440);

INSERT INTO produk(id, kode, barcode, nama, kategori_id, satuan_dasar,
                   harga_pokok_rata, harga_jual_dasar, harga_minimum, titik_pesan_ulang, aktif, dibuat_pada)
SELECT gen_random_uuid(), t.kode, '899' || lpad(t.urut::text, 10, '0'), t.nama,
       k.id, t.sd, t.hpp, t.jual, t.minim, t.tpu, true,
       now() - interval '200 days'
FROM tmp_produk t JOIN kategori k ON k.nama = t.kat;

-- Satuan dasar selalu ada dengan faktor 1, lalu satuan tengah & besar bila diisi.
INSERT INTO produk_satuan(produk_id, nama, faktor, barcode, urutan)
SELECT p.id, t.sd, 1, p.barcode, 1 FROM tmp_produk t JOIN produk p ON p.kode = t.kode;

INSERT INTO produk_satuan(produk_id, nama, faktor, barcode, urutan)
SELECT p.id, t.st, t.ft, NULL, 2
FROM tmp_produk t JOIN produk p ON p.kode = t.kode WHERE t.st IS NOT NULL;

INSERT INTO produk_satuan(produk_id, nama, faktor, barcode, urutan)
SELECT p.id, t.sb, t.fb, NULL, 3
FROM tmp_produk t JOIN produk p ON p.kode = t.kode WHERE t.sb IS NOT NULL;

-- ------------------------------------------------------------
-- Pelanggan (55) — sebaran level harga, limit kredit, dan tempo
-- ------------------------------------------------------------
INSERT INTO pelanggan(kode, nama, telepon, alamat, level_harga_id, limit_kredit, tempo_hari, aktif, dibuat_pada)
SELECT
    'PLG-' || lpad(i::text, 3, '0'),
    (ARRAY['Warung','Toko','Kios','UD','CV','Grosir','Agen','Warung Sembako'])[1 + ((i * 3) % 8)]
        || ' ' || (ARRAY['Berkah','Makmur','Sejahtera','Jaya','Amanah','Barokah','Sentosa','Mulia',
                         'Rejeki','Harapan','Bahagia','Subur','Sinar','Cahaya','Anugerah'])[1 + ((i * 7) % 15)]
        || ' ' || (ARRAY['Abadi','Baru','Utama','Indah','Mandiri','Bersama'])[1 + ((i * 11) % 6)],
    '0812' || lpad(((i * 137931) % 100000000)::text, 8, '0'),
    'Jl. ' || (ARRAY['Melati','Mawar','Kenanga','Anggrek','Cempaka','Dahlia','Flamboyan'])[1 + ((i * 5) % 7)]
        || ' No. ' || (1 + (i * 13) % 180)::text,
    CASE WHEN i % 7 = 0 THEN (SELECT id FROM level_harga WHERE nama = 'Agen')
         WHEN i % 3 = 0 THEN (SELECT id FROM level_harga WHERE nama = 'Grosir')
         ELSE (SELECT id FROM level_harga WHERE nama = 'Eceran') END,
    CASE WHEN i % 7 = 0 THEN 40000000 WHEN i % 3 = 0 THEN 15000000
         WHEN i % 4 = 0 THEN 3000000 ELSE 0 END,
    CASE WHEN i % 7 = 0 THEN 21 WHEN i % 3 = 0 THEN 14
         WHEN i % 4 = 0 THEN 7 ELSE 0 END,
    i % 25 <> 0,                                  -- sebagian kecil nonaktif
    now() - ((200 - i) || ' days')::interval
FROM generate_series(1, 55) i;

-- Satu pelanggan tunai tanpa nama, untuk pembeli lewat.
INSERT INTO pelanggan(kode, nama, telepon, level_harga_id, limit_kredit, tempo_hari, aktif, dibuat_pada)
VALUES ('PLG-000', 'Pembeli Umum', NULL,
        (SELECT id FROM level_harga WHERE nama = 'Eceran'), 0, 0, true, now() - interval '200 days');

-- ------------------------------------------------------------
-- Pemasok (55)
-- ------------------------------------------------------------
INSERT INTO pemasok(kode, nama, telepon, alamat, tempo_hari, aktif)
SELECT
    'SUP-' || lpad(i::text, 3, '0'),
    (ARRAY['PT','CV','UD'])[1 + (i % 3)]
        || ' ' || (ARRAY['Sumber','Mitra','Karya','Bina','Tunas','Cipta','Prima','Graha',
                         'Surya','Nusa','Buana','Adi'])[1 + ((i * 5) % 12)]
        || ' ' || (ARRAY['Pangan','Sejahtera','Niaga','Boga','Sentosa','Perkasa','Lestari',
                         'Makmur','Abadi','Jaya'])[1 + ((i * 9) % 10)],
    '021' || lpad(((i * 641) % 100000000)::text, 8, '0'),
    'Kawasan Industri Blok ' || chr(65 + (i % 20)) || '-' || (1 + (i * 7) % 40)::text,
    (ARRAY[7, 14, 21, 30, 30, 45])[1 + (i % 6)],
    i % 20 <> 0
FROM generate_series(1, 55) i;

-- ------------------------------------------------------------
-- Gudang (8) — master referensi di bawah cabang
-- ------------------------------------------------------------
INSERT INTO gudang(cabang_id, kode, nama, alamat, aktif, dibuat_pada)
SELECT c.id, 'GD-' || lpad(i::text, 2, '0'),
       (ARRAY['Gudang Utama','Gudang Sembako','Gudang Minuman','Gudang Kebersihan',
              'Gudang Transit','Gudang Belakang','Gudang Cadangan','Gudang Retur'])[i],
       'Jl. Gudang Raya No. ' || (i * 12)::text,
       i <> 8,
       now() - interval '190 days'
FROM generate_series(1, 8) i CROSS JOIN (SELECT id FROM cabang ORDER BY kode LIMIT 1) c;

-- ------------------------------------------------------------
-- Aturan harga bertingkat untuk sebagian barang
--   Grosir mulai 12 satuan dasar, Agen mulai 60 satuan dasar.
-- ------------------------------------------------------------
INSERT INTO aturan_harga(produk_id, level_harga_id, pelanggan_id, qty_min_dasar, harga_dasar, aktif)
SELECT p.id, (SELECT id FROM level_harga WHERE nama = 'Grosir'), NULL, 12,
       GREATEST(round(p.harga_jual_dasar * 0.94, 2), p.harga_minimum), true
FROM produk p WHERE (SELECT count(*) FROM produk_satuan ps WHERE ps.produk_id = p.id) > 1;

INSERT INTO aturan_harga(produk_id, level_harga_id, pelanggan_id, qty_min_dasar, harga_dasar, aktif)
SELECT p.id, (SELECT id FROM level_harga WHERE nama = 'Agen'), NULL, 60,
       GREATEST(round(p.harga_jual_dasar * 0.89, 2), p.harga_minimum), true
FROM produk p WHERE (SELECT count(*) FROM produk_satuan ps WHERE ps.produk_id = p.id) > 1;

-- ------------------------------------------------------------
-- Transaksi: saldo awal, lalu pembelian & penjualan berurutan waktu
-- ------------------------------------------------------------
CREATE TEMP TABLE tmp_event (id serial, jenis text, waktu timestamptz) ON COMMIT DROP;

-- Waktu dokumen dipatok ke jam buka toko (07.00-21.00), bukan tersebar 24 jam,
-- supaya laporan "jam paling ramai" memberi gambaran yang masuk akal.
INSERT INTO tmp_event(jenis, waktu)
SELECT 'PB', LEAST(
    date_trunc('day', now())
        - (floor((62 - i) * 150.0 / 62)::int || ' days')::interval
        + ((8 * 60 + ((i * 37) % 540)) || ' minutes')::interval,
    now() - interval '5 minutes')
FROM generate_series(1, 62) i;

-- Penjualan dirapatkan di 92 hari terakhir (beberapa nota per hari, termasuk hari ini)
-- supaya dasbor dan rekap harian punya isi yang wajar untuk dilihat.
INSERT INTO tmp_event(jenis, waktu)
SELECT 'NJ', LEAST(
    date_trunc('day', now())
        - (floor((240 - i) * 92.0 / 240)::int || ' days')::interval
        + ((7 * 60 + ((i * 149) % 840)) || ' minutes')::interval,
    now() - interval '2 minutes')
FROM generate_series(1, 240) i;

DO $seed$
DECLARE
    v_cabang        uuid;
    v_pemilik       uuid;
    v_kasir         uuid;
    v_kasir_list    uuid[];

    ev              record;
    k               int;
    v_lines         int;

    -- pembelian
    v_pb_id         uuid;
    v_pb_nomor      varchar;
    v_pemasok       uuid;
    v_tempo         int;
    v_total         numeric;
    v_terbayar      numeric;
    v_undi          numeric;

    -- baris & stok
    v_produk        uuid;
    v_satuan        varchar;
    v_faktor        numeric;
    v_qty           numeric;
    v_qty_dasar     numeric;
    v_harga         numeric;
    v_sub           numeric;
    v_saldo         numeric;
    v_hpp           numeric;
    v_hpp_baru      numeric;
    v_hpp_dasar     numeric;

    -- penjualan
    v_nj_id         uuid;
    v_nj_nomor      varchar;
    v_pelanggan     uuid;
    v_level         text;
    v_tempo_plg     int;
    v_metode        varchar;
    v_subtotal      numeric;
    v_hpp_total     numeric;
    v_diskon        numeric;
    v_nota_total    numeric;
    v_dibayar       numeric;
    v_jatuh_tempo   date;
    v_piutang_id    uuid;
    v_diskon_level  numeric;
    v_harga_dasar   numeric;
    v_minimum       numeric;
    v_sumber        varchar;
    v_laba          numeric;
BEGIN
    SELECT id INTO v_cabang FROM cabang ORDER BY kode LIMIT 1;
    SELECT id INTO v_pemilik FROM pengguna WHERE username = 'pemilik';
    SELECT array_agg(id) INTO v_kasir_list FROM pengguna WHERE aktif;

    -- Saldo awal: setiap barang punya stok pembuka agar penjualan paling awal
    -- tetap punya barang untuk dijual.
    INSERT INTO stok(cabang_id, produk_id, qty_dasar, diperbarui_pada)
    SELECT v_cabang, p.id, t.stok_awal, now() - interval '160 days'
    FROM produk p JOIN tmp_produk t ON t.kode = p.kode;

    INSERT INTO kartu_stok(cabang_id, produk_id, waktu, jenis, referensi_nomor,
                           qty_masuk, qty_keluar, saldo_dasar, hpp_dasar, catatan)
    SELECT v_cabang, p.id, now() - interval '160 days', 'Penyesuaian', 'SALDO-AWAL',
           t.stok_awal, 0, t.stok_awal, p.harga_pokok_rata, 'Saldo awal pembukaan sistem'
    FROM produk p JOIN tmp_produk t ON t.kode = p.kode;

    FOR ev IN SELECT jenis, waktu FROM tmp_event ORDER BY waktu, id LOOP

        -- ============ PEMBELIAN ============
        IF ev.jenis = 'PB' THEN
            SELECT id, tempo_hari INTO v_pemasok, v_tempo
            FROM pemasok WHERE aktif ORDER BY random() LIMIT 1;

            v_pb_nomor := nomor_berikutnya('PB', to_char(ev.waktu, 'YYYYMM'));
            v_pb_id := gen_random_uuid();

            INSERT INTO pembelian(id, nomor, cabang_id, pemasok_id, tanggal, status,
                                  jatuh_tempo, total, terbayar, dibuat_oleh, dibuat_pada)
            VALUES (v_pb_id, v_pb_nomor, v_cabang, v_pemasok, ev.waktu::date, 'Diterima',
                    ev.waktu::date + v_tempo, 0, 0, v_pemilik, ev.waktu);

            v_total := 0;
            v_lines := 1 + floor(random() * 4)::int;

            FOR k IN 1..v_lines LOOP
                -- Beli dalam satuan terbesar yang dimiliki barang.
                SELECT p.id, p.harga_pokok_rata, ps.nama, ps.faktor
                  INTO v_produk, v_hpp, v_satuan, v_faktor
                FROM produk p
                JOIN produk_satuan ps ON ps.produk_id = p.id
                WHERE p.aktif
                  AND ps.faktor = (SELECT max(faktor) FROM produk_satuan x WHERE x.produk_id = p.id)
                ORDER BY random() LIMIT 1;

                CONTINUE WHEN v_produk IS NULL;

                v_qty := 2 + floor(random() * 14)::int;
                v_qty_dasar := v_qty * v_faktor;
                -- Harga beli bergerak di sekitar harga pokok berjalan.
                v_hpp_dasar := round((v_hpp * (0.93 + random() * 0.15))::numeric, 4);
                v_harga := round(v_hpp_dasar * v_faktor, 2);
                v_sub := round(v_qty * v_harga, 2);

                INSERT INTO pembelian_baris(pembelian_id, produk_id, satuan_nama, faktor,
                                            qty, qty_dasar, harga_satuan, subtotal)
                VALUES (v_pb_id, v_produk, v_satuan, v_faktor, v_qty, v_qty_dasar, v_harga, v_sub);

                -- Stok masuk + harga pokok rata-rata bergerak
                SELECT qty_dasar INTO v_saldo FROM stok
                 WHERE cabang_id = v_cabang AND produk_id = v_produk FOR UPDATE;

                v_hpp_baru := round(((v_saldo * v_hpp) + (v_qty_dasar * v_hpp_dasar))
                                    / (v_saldo + v_qty_dasar), 4);
                UPDATE produk SET harga_pokok_rata = v_hpp_baru WHERE id = v_produk;
                UPDATE stok SET qty_dasar = qty_dasar + v_qty_dasar, diperbarui_pada = ev.waktu
                 WHERE cabang_id = v_cabang AND produk_id = v_produk;

                INSERT INTO kartu_stok(cabang_id, produk_id, waktu, jenis, referensi_id,
                                       referensi_nomor, qty_masuk, qty_keluar, saldo_dasar, hpp_dasar)
                VALUES (v_cabang, v_produk, ev.waktu, 'Pembelian', v_pb_id, v_pb_nomor,
                        v_qty_dasar, 0, v_saldo + v_qty_dasar, v_hpp_baru);

                v_total := v_total + v_sub;
            END LOOP;

            -- Hutang lahir bersamaan dengan penerimaan barang.
            v_undi := random();
            v_terbayar := CASE WHEN v_undi < 0.45 THEN v_total
                               WHEN v_undi < 0.65 THEN round(v_total * 0.4, 2)
                               ELSE 0 END;

            UPDATE pembelian SET total = v_total, terbayar = v_terbayar WHERE id = v_pb_id;

            INSERT INTO hutang(pemasok_id, pembelian_id, tanggal, jatuh_tempo,
                               jumlah, terbayar, status)
            VALUES (v_pemasok, v_pb_id, ev.waktu::date, ev.waktu::date + v_tempo,
                    v_total, v_terbayar,
                    CASE WHEN v_terbayar >= v_total THEN 'Lunas' ELSE 'Terbuka' END);

            IF v_terbayar > 0 THEN
                INSERT INTO hutang_pembayaran(hutang_id, tanggal, jumlah, metode, dicatat_oleh, dibuat_pada)
                SELECT h.id, LEAST(ev.waktu::date + v_tempo, current_date), v_terbayar,
                       (ARRAY['Transfer','Tunai'])[1 + floor(random() * 2)::int], v_pemilik, ev.waktu
                FROM hutang h WHERE h.pembelian_id = v_pb_id;
            END IF;

        -- ============ PENJUALAN ============
        ELSE
            -- 40% pembeli lewat tanpa identitas.
            IF random() < 0.4 THEN
                v_pelanggan := NULL;
                v_level := 'Eceran';
                v_tempo_plg := 0;
            ELSE
                SELECT pl.id, coalesce(lh.nama, 'Eceran'), pl.tempo_hari
                  INTO v_pelanggan, v_level, v_tempo_plg
                FROM pelanggan pl
                LEFT JOIN level_harga lh ON lh.id = pl.level_harga_id
                WHERE pl.aktif ORDER BY random() LIMIT 1;
            END IF;

            v_kasir := v_kasir_list[1 + floor(random() * array_length(v_kasir_list, 1))::int];
            v_nj_nomor := nomor_berikutnya('NJ', to_char(ev.waktu, 'YYYYMM'));
            v_nj_id := gen_random_uuid();

            v_subtotal := 0;
            v_hpp_total := 0;
            v_lines := 1 + floor(random() * 5)::int;

            INSERT INTO penjualan(id, nomor, cabang_id, pelanggan_id, kasir_id, waktu, metode_bayar,
                                  subtotal, diskon, total, dibayar, kembalian, hpp_total, laba_kotor,
                                  status, dibuat_pada)
            VALUES (v_nj_id, v_nj_nomor, v_cabang, v_pelanggan, v_kasir, ev.waktu, 'Tunai',
                    0, 0, 0, 0, 0, 0, 0, 'Selesai', ev.waktu);

            FOR k IN 1..v_lines LOOP
                -- Hanya barang yang stoknya cukup untuk satu satuan yang dipilih.
                SELECT p.id, p.harga_jual_dasar, p.harga_minimum, p.harga_pokok_rata,
                       ps.nama, ps.faktor, s.qty_dasar
                  INTO v_produk, v_harga_dasar, v_minimum, v_hpp_dasar,
                       v_satuan, v_faktor, v_saldo
                FROM stok s
                JOIN produk p ON p.id = s.produk_id
                JOIN produk_satuan ps ON ps.produk_id = p.id
                WHERE s.cabang_id = v_cabang AND p.aktif AND ps.faktor <= s.qty_dasar
                ORDER BY random() LIMIT 1;

                CONTINUE WHEN v_produk IS NULL;

                v_qty := 1 + floor(random() * LEAST(8, floor(v_saldo / v_faktor)))::int;
                v_qty_dasar := v_qty * v_faktor;

                -- Harga bertingkat: makin besar kuantitas & makin tinggi level, makin murah,
                -- tetapi tidak pernah menembus harga minimum.
                v_diskon_level := 1.0;
                v_sumber := 'Dasar';
                IF v_level = 'Agen' AND v_qty_dasar >= 60 THEN
                    v_diskon_level := 0.89; v_sumber := 'Aturan';
                ELSIF v_level = 'Grosir' AND v_qty_dasar >= 12 THEN
                    v_diskon_level := 0.94; v_sumber := 'Aturan';
                END IF;

                v_harga := round(GREATEST(v_harga_dasar * v_diskon_level, v_minimum) * v_faktor, 2);
                v_sub := round(v_qty * v_harga, 2);
                v_laba := round(v_sub - (v_hpp_dasar * v_qty_dasar), 2);

                INSERT INTO penjualan_baris(penjualan_id, produk_id, satuan_nama, faktor, qty,
                                            qty_dasar, harga_satuan, diskon_baris, subtotal,
                                            hpp_dasar, laba_kotor, sumber_harga)
                VALUES (v_nj_id, v_produk, v_satuan, v_faktor, v_qty, v_qty_dasar, v_harga,
                        0, v_sub, v_hpp_dasar, v_laba, v_sumber);

                UPDATE stok SET qty_dasar = qty_dasar - v_qty_dasar, diperbarui_pada = ev.waktu
                 WHERE cabang_id = v_cabang AND produk_id = v_produk;

                INSERT INTO kartu_stok(cabang_id, produk_id, waktu, jenis, referensi_id,
                                       referensi_nomor, qty_masuk, qty_keluar, saldo_dasar, hpp_dasar)
                VALUES (v_cabang, v_produk, ev.waktu, 'Penjualan', v_nj_id, v_nj_nomor,
                        0, v_qty_dasar, v_saldo - v_qty_dasar, v_hpp_dasar);

                v_subtotal := v_subtotal + v_sub;
                v_hpp_total := v_hpp_total + round(v_hpp_dasar * v_qty_dasar, 2);
            END LOOP;

            -- Nota yang tidak kebagian barang sama sekali dibuang.
            IF v_subtotal = 0 THEN
                DELETE FROM penjualan WHERE id = v_nj_id;
                CONTINUE;
            END IF;

            v_diskon := CASE WHEN random() < 0.18
                             THEN round((v_subtotal * (0.01 + random() * 0.03))::numeric, -2)
                             ELSE 0 END;
            v_nota_total := round(v_subtotal - v_diskon, 2);

            -- Tempo hanya untuk pelanggan terdaftar yang memang punya tenggat.
            IF v_pelanggan IS NOT NULL AND v_tempo_plg > 0 AND random() < 0.35 THEN
                v_metode := 'Tempo';
                v_dibayar := 0;
                v_jatuh_tempo := ev.waktu::date + v_tempo_plg;
            ELSE
                v_undi := random();
                v_metode := CASE WHEN v_undi < 0.58 THEN 'Tunai'
                                 WHEN v_undi < 0.82 THEN 'QRIS'
                                 ELSE 'Transfer' END;
                -- Pembayaran tunai dibulatkan ke atas seperti kebiasaan di kasir.
                v_dibayar := CASE WHEN v_metode = 'Tunai'
                                  THEN ceil(v_nota_total / 5000) * 5000
                                  ELSE v_nota_total END;
                v_jatuh_tempo := NULL;
            END IF;

            UPDATE penjualan
               SET metode_bayar = v_metode, subtotal = v_subtotal, diskon = v_diskon,
                   total = v_nota_total, dibayar = v_dibayar,
                   -- nota tempo belum dibayar sama sekali, jadi tidak ada kembalian
                   kembalian = GREATEST(v_dibayar - v_nota_total, 0), hpp_total = v_hpp_total,
                   laba_kotor = v_nota_total - v_hpp_total, jatuh_tempo = v_jatuh_tempo
             WHERE id = v_nj_id;

            IF v_metode = 'Tempo' THEN
                v_undi := random();
                v_terbayar := CASE WHEN v_undi < 0.35 THEN v_nota_total
                                   WHEN v_undi < 0.55 THEN round(v_nota_total * 0.5, 2)
                                   ELSE 0 END;

                v_piutang_id := gen_random_uuid();
                INSERT INTO piutang(id, pelanggan_id, penjualan_id, tanggal, jatuh_tempo,
                                    jumlah, terbayar, status)
                VALUES (v_piutang_id, v_pelanggan, v_nj_id, ev.waktu::date, v_jatuh_tempo,
                        v_nota_total, v_terbayar,
                        CASE WHEN v_terbayar >= v_nota_total THEN 'Lunas' ELSE 'Terbuka' END);

                IF v_terbayar > 0 THEN
                    INSERT INTO piutang_pembayaran(piutang_id, tanggal, jumlah, metode,
                                                   dicatat_oleh, dibuat_pada)
                    VALUES (v_piutang_id, LEAST(v_jatuh_tempo, current_date), v_terbayar,
                            (ARRAY['Tunai','Transfer'])[1 + floor(random() * 2)::int],
                            v_kasir, ev.waktu);
                END IF;
            END IF;
        END IF;
    END LOOP;
END
$seed$;

COMMIT;
