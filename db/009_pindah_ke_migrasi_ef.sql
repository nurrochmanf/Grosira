-- ============================================================
-- GROSIRA - Pindah dari berkas SQL bernomor ke migrasi EF Core
-- Jalankan: psql -U postgres -d grosira -f 009_pindah_ke_migrasi_ef.sql
--
-- HANYA untuk basis data yang sudah terlanjur dibangun lewat berkas
-- 001-008. Basis data baru tidak perlu berkas ini sama sekali: cukup
--     dotnet ef database update
-- yang membangun seluruh skema dari nol.
--
-- Berkas ini mengerjakan dua hal:
--
--   1. Menyamakan bentuk basis data lama dengan hasil migrasi. EF Core
--      membuat indeks pada setiap kolom kunci asing, sedangkan skema
--      tulisan tangan dulu tidak. Tanpa penyamaan ini, basis data lama
--      dan basis data baru berbeda bentuk, dan perubahan skema berikutnya
--      bisa berlaku berbeda di keduanya.
--
--   2. Menandai migrasi awal sebagai sudah dijalankan, supaya EF tidak
--      mencoba membuat ulang tabel yang isinya sudah ada.
--
-- Setelah berkas ini dijalankan, berkas 001-008 tidak dipakai lagi.
-- Perubahan skema berikutnya lewat "dotnet ef migrations add".
-- ============================================================

BEGIN;

-- ------------------------------------------------------------
-- 1. Indeks kunci asing yang dibuat EF Core
-- ------------------------------------------------------------
CREATE INDEX IF NOT EXISTS "IX_aturan_harga_level_harga_id" ON public.aturan_harga (level_harga_id);
CREATE INDEX IF NOT EXISTS "IX_aturan_harga_pelanggan_id" ON public.aturan_harga (pelanggan_id);
CREATE INDEX IF NOT EXISTS "IX_aturan_harga_satuan_id" ON public.aturan_harga (satuan_id);
CREATE INDEX IF NOT EXISTS "IX_hutang_pembayaran_dicatat_oleh" ON public.hutang_pembayaran (dicatat_oleh);
CREATE INDEX IF NOT EXISTS "IX_kartu_stok_produk_id" ON public.kartu_stok (produk_id);
CREATE INDEX IF NOT EXISTS "IX_kas_mutasi_dicatat_oleh" ON public.kas_mutasi (dicatat_oleh);
CREATE INDEX IF NOT EXISTS "IX_opname_baris_opname_id" ON public.opname_baris (opname_id);
CREATE INDEX IF NOT EXISTS "IX_opname_baris_produk_id" ON public.opname_baris (produk_id);
CREATE INDEX IF NOT EXISTS "IX_opname_cabang_id" ON public.opname (cabang_id);
CREATE INDEX IF NOT EXISTS "IX_opname_dibuat_oleh" ON public.opname (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_pelanggan_level_harga_id" ON public.pelanggan (level_harga_id);
CREATE INDEX IF NOT EXISTS "IX_pembelian_baris_produk_id" ON public.pembelian_baris (produk_id);
CREATE INDEX IF NOT EXISTS "IX_pembelian_cabang_id" ON public.pembelian (cabang_id);
CREATE INDEX IF NOT EXISTS "IX_pembelian_dibatalkan_oleh" ON public.pembelian (dibatalkan_oleh);
CREATE INDEX IF NOT EXISTS "IX_pembelian_dibuat_oleh" ON public.pembelian (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_pembelian_pemasok_id" ON public.pembelian (pemasok_id);
CREATE INDEX IF NOT EXISTS "IX_penerimaan_baris_pembelian_baris_id" ON public.penerimaan_baris (pembelian_baris_id);
CREATE INDEX IF NOT EXISTS "IX_penerimaan_baris_produk_id" ON public.penerimaan_baris (produk_id);
CREATE INDEX IF NOT EXISTS "IX_penerimaan_cabang_id" ON public.penerimaan (cabang_id);
CREATE INDEX IF NOT EXISTS "IX_penerimaan_dibuat_oleh" ON public.penerimaan (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_pengiriman_baris_penjualan_baris_id" ON public.pengiriman_baris (penjualan_baris_id);
CREATE INDEX IF NOT EXISTS "IX_pengiriman_baris_produk_id" ON public.pengiriman_baris (produk_id);
CREATE INDEX IF NOT EXISTS "IX_pengiriman_dibatalkan_oleh" ON public.pengiriman (dibatalkan_oleh);
CREATE INDEX IF NOT EXISTS "IX_pengiriman_dibuat_oleh" ON public.pengiriman (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_penjualan_dibatalkan_oleh" ON public.penjualan (dibatalkan_oleh);
CREATE INDEX IF NOT EXISTS "IX_penjualan_kasir_id" ON public.penjualan (kasir_id);
CREATE INDEX IF NOT EXISTS "IX_piutang_pembayaran_dicatat_oleh" ON public.piutang_pembayaran (dicatat_oleh);
CREATE INDEX IF NOT EXISTS "IX_piutang_pembayaran_piutang_id" ON public.piutang_pembayaran (piutang_id);
CREATE INDEX IF NOT EXISTS "IX_piutang_penjualan_id" ON public.piutang (penjualan_id);
CREATE INDEX IF NOT EXISTS "IX_produk_kategori_id" ON public.produk (kategori_id);
CREATE INDEX IF NOT EXISTS "IX_retur_pembelian_baris_produk_id" ON public.retur_pembelian_baris (produk_id);
CREATE INDEX IF NOT EXISTS "IX_retur_pembelian_dibuat_oleh" ON public.retur_pembelian (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_retur_pembelian_pemasok_id" ON public.retur_pembelian (pemasok_id);
CREATE INDEX IF NOT EXISTS "IX_retur_penjualan_dibuat_oleh" ON public.retur_penjualan (dibuat_oleh);
CREATE INDEX IF NOT EXISTS "IX_retur_penjualan_shift_id" ON public.retur_penjualan (shift_id);
CREATE INDEX IF NOT EXISTS "IX_shift_kasir_ditutup_oleh" ON public.shift_kasir (ditutup_oleh);
CREATE INDEX IF NOT EXISTS "IX_stok_produk_id" ON public.stok (produk_id);

-- ------------------------------------------------------------
-- 2. Tandai migrasi awal sebagai sudah dijalankan
-- ------------------------------------------------------------
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId"    character varying(150) NOT NULL,
    "ProductVersion" character varying(32)  NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260820205410_Awal', '8.0.8')
ON CONFLICT ("MigrationId") DO NOTHING;

COMMIT;
