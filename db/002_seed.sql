-- ============================================================
-- GROSIRA - Data contoh untuk demo
-- Password semua pengguna: grosira123
-- ============================================================

INSERT INTO cabang (id, kode, nama, alamat) VALUES
  ('11111111-1111-1111-1111-111111111111', 'PST', 'Toko Pusat', 'Pasar Induk Kramat Jati, Jakarta');

-- Pengguna demo (pemilik/kasir, sandi grosira123) dibuat otomatis oleh API
-- saat pertama kali dijalankan, agar hash BCrypt-nya benar. Lihat Data/Seeder.cs.

INSERT INTO level_harga (id, nama, urutan) VALUES
  ('22222222-0000-0000-0000-000000000001', 'Eceran', 1),
  ('22222222-0000-0000-0000-000000000002', 'Grosir', 2),
  ('22222222-0000-0000-0000-000000000003', 'Agen',   3);

INSERT INTO kategori (id, nama) VALUES
  ('33333333-0000-0000-0000-000000000001', 'Sembako'),
  ('33333333-0000-0000-0000-000000000002', 'Minuman'),
  ('33333333-0000-0000-0000-000000000003', 'Kebersihan');

-- Produk: harga selalu per satuan dasar (pcs)
INSERT INTO produk (id, kode, barcode, nama, kategori_id, satuan_dasar,
                    harga_pokok_rata, harga_jual_dasar, harga_minimum, titik_pesan_ulang) VALUES
  ('44444444-0000-0000-0000-000000000001', 'GLA-50', '8991234500011', 'Gula pasir 50 kg',
   '33333333-0000-0000-0000-000000000001', 'sak', 620000, 675000, 640000, 10),
  ('44444444-0000-0000-0000-000000000002', 'MYK-2L', '8991234500028', 'Minyak goreng 2 L',
   '33333333-0000-0000-0000-000000000001', 'pcs', 32000, 39000, 34000, 240),
  ('44444444-0000-0000-0000-000000000003', 'KOP-SCH', '8991234500035', 'Kopi sachet',
   '33333333-0000-0000-0000-000000000002', 'pcs', 1200, 1600, 1350, 2000),
  ('44444444-0000-0000-0000-000000000004', 'SBN-BTG', '8991234500042', 'Sabun batang',
   '33333333-0000-0000-0000-000000000003', 'pcs', 2600, 3200, 2800, 1000);

INSERT INTO produk_satuan (produk_id, nama, faktor, urutan) VALUES
  ('44444444-0000-0000-0000-000000000001', 'sak',   1,  1),
  ('44444444-0000-0000-0000-000000000002', 'pcs',   1,  1),
  ('44444444-0000-0000-0000-000000000002', 'lusin', 12, 2),
  ('44444444-0000-0000-0000-000000000002', 'dus',   36, 3),
  ('44444444-0000-0000-0000-000000000003', 'pcs',   1,   1),
  ('44444444-0000-0000-0000-000000000003', 'renceng',12, 2),
  ('44444444-0000-0000-0000-000000000003', 'dus',   600, 3),
  ('44444444-0000-0000-0000-000000000004', 'pcs',   1,  1),
  ('44444444-0000-0000-0000-000000000004', 'lusin', 12, 2),
  ('44444444-0000-0000-0000-000000000004', 'dus',   72, 3);

-- Harga bertingkat: level x rentang kuantitas (satuan dasar)
INSERT INTO aturan_harga (produk_id, level_harga_id, qty_min_dasar, harga_dasar) VALUES
  -- Minyak goreng 2 L
  ('44444444-0000-0000-0000-000000000002', '22222222-0000-0000-0000-000000000002', 12,  38000),
  ('44444444-0000-0000-0000-000000000002', '22222222-0000-0000-0000-000000000002', 36,  37500),
  ('44444444-0000-0000-0000-000000000002', '22222222-0000-0000-0000-000000000003', 36,  36500),
  -- Kopi sachet
  ('44444444-0000-0000-0000-000000000003', '22222222-0000-0000-0000-000000000002', 600, 1500),
  ('44444444-0000-0000-0000-000000000003', '22222222-0000-0000-0000-000000000003', 1200,1450),
  -- Sabun batang
  ('44444444-0000-0000-0000-000000000004', '22222222-0000-0000-0000-000000000002', 72,  3000);

INSERT INTO pelanggan (id, kode, nama, telepon, level_harga_id, limit_kredit, tempo_hari) VALUES
  ('55555555-0000-0000-0000-000000000001', 'PLG-001', 'Warung Berkah', '081200000001',
   '22222222-0000-0000-0000-000000000002', 15000000, 14),
  ('55555555-0000-0000-0000-000000000002', 'PLG-002', 'Toko Sinar Jaya', '081200000002',
   '22222222-0000-0000-0000-000000000003', 40000000, 21),
  ('55555555-0000-0000-0000-000000000003', 'PLG-003', 'Pembeli Umum', NULL,
   '22222222-0000-0000-0000-000000000001', 0, 0);

INSERT INTO pemasok (id, kode, nama, telepon, tempo_hari) VALUES
  ('66666666-0000-0000-0000-000000000001', 'SUP-001', 'PT Sumber Pangan', '02100000001', 30),
  ('66666666-0000-0000-0000-000000000002', 'SUP-002', 'CV Mitra Konsumsi', '02100000002', 14);

-- Saldo stok awal
INSERT INTO stok (cabang_id, produk_id, qty_dasar) VALUES
  ('11111111-1111-1111-1111-111111111111', '44444444-0000-0000-0000-000000000001', 45),
  ('11111111-1111-1111-1111-111111111111', '44444444-0000-0000-0000-000000000002', 720),
  ('11111111-1111-1111-1111-111111111111', '44444444-0000-0000-0000-000000000003', 6000),
  ('11111111-1111-1111-1111-111111111111', '44444444-0000-0000-0000-000000000004', 1440);

INSERT INTO kartu_stok (cabang_id, produk_id, jenis, qty_masuk, saldo_dasar, hpp_dasar, catatan)
SELECT s.cabang_id, s.produk_id, 'Penyesuaian', s.qty_dasar, s.qty_dasar, p.harga_pokok_rata, 'Saldo awal'
FROM stok s JOIN produk p ON p.id = s.produk_id;
