using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Data;

public class GrosiraDbContext : DbContext
{
    public GrosiraDbContext(DbContextOptions<GrosiraDbContext> options) : base(options) { }

    public DbSet<Cabang> Cabang => Set<Cabang>();
    public DbSet<Gudang> Gudang => Set<Gudang>();
    public DbSet<Pengguna> Pengguna => Set<Pengguna>();
    public DbSet<Kategori> Kategori => Set<Kategori>();
    public DbSet<Produk> Produk => Set<Produk>();
    public DbSet<ProdukSatuan> ProdukSatuan => Set<ProdukSatuan>();
    public DbSet<LevelHarga> LevelHarga => Set<LevelHarga>();
    public DbSet<Pelanggan> Pelanggan => Set<Pelanggan>();
    public DbSet<AturanHarga> AturanHarga => Set<AturanHarga>();
    public DbSet<Pemasok> Pemasok => Set<Pemasok>();
    public DbSet<Pembelian> Pembelian => Set<Pembelian>();
    public DbSet<PembelianBaris> PembelianBaris => Set<PembelianBaris>();
    public DbSet<Penjualan> Penjualan => Set<Penjualan>();
    public DbSet<PenjualanBaris> PenjualanBaris => Set<PenjualanBaris>();
    public DbSet<Stok> Stok => Set<Stok>();
    public DbSet<KartuStok> KartuStok => Set<KartuStok>();
    public DbSet<Opname> Opname => Set<Opname>();
    public DbSet<OpnameBaris> OpnameBaris => Set<OpnameBaris>();
    public DbSet<Piutang> Piutang => Set<Piutang>();
    public DbSet<PiutangPembayaran> PiutangPembayaran => Set<PiutangPembayaran>();
    public DbSet<Hutang> Hutang => Set<Hutang>();
    public DbSet<HutangPembayaran> HutangPembayaran => Set<HutangPembayaran>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Cabang>(e => { e.ToTable("cabang"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Kode).HasColumnName("kode"); e.Property(x => x.Nama).HasColumnName("nama");
            e.Property(x => x.Alamat).HasColumnName("alamat"); e.Property(x => x.Aktif).HasColumnName("aktif");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada"); });

        b.Entity<Gudang>(e => { e.ToTable("gudang"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CabangId).HasColumnName("cabang_id"); e.Property(x => x.Kode).HasColumnName("kode");
            e.Property(x => x.Nama).HasColumnName("nama"); e.Property(x => x.Alamat).HasColumnName("alamat");
            e.Property(x => x.Aktif).HasColumnName("aktif"); e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasOne(x => x.Cabang).WithMany().HasForeignKey(x => x.CabangId); });

        b.Entity<Pengguna>(e => { e.ToTable("pengguna"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CabangId).HasColumnName("cabang_id"); e.Property(x => x.Nama).HasColumnName("nama");
            e.Property(x => x.Username).HasColumnName("username");
            e.Property(x => x.PasswordHash).HasColumnName("password_hash");
            e.Property(x => x.Peran).HasColumnName("peran"); e.Property(x => x.Aktif).HasColumnName("aktif");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasOne(x => x.Cabang).WithMany().HasForeignKey(x => x.CabangId); });

        b.Entity<Kategori>(e => { e.ToTable("kategori"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nama).HasColumnName("nama"); });

        b.Entity<Produk>(e => { e.ToTable("produk"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Kode).HasColumnName("kode"); e.Property(x => x.Barcode).HasColumnName("barcode");
            e.Property(x => x.Nama).HasColumnName("nama"); e.Property(x => x.KategoriId).HasColumnName("kategori_id");
            e.Property(x => x.SatuanDasar).HasColumnName("satuan_dasar");
            e.Property(x => x.HargaPokokRata).HasColumnName("harga_pokok_rata");
            e.Property(x => x.HargaJualDasar).HasColumnName("harga_jual_dasar");
            e.Property(x => x.HargaMinimum).HasColumnName("harga_minimum");
            e.Property(x => x.TitikPesanUlang).HasColumnName("titik_pesan_ulang");
            e.Property(x => x.PakaiBatch).HasColumnName("pakai_batch");
            e.Property(x => x.Aktif).HasColumnName("aktif");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasMany(x => x.Satuan).WithOne(x => x.Produk!).HasForeignKey(x => x.ProdukId); });

        b.Entity<ProdukSatuan>(e => { e.ToTable("produk_satuan"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id"); e.Property(x => x.Nama).HasColumnName("nama");
            e.Property(x => x.Faktor).HasColumnName("faktor"); e.Property(x => x.Barcode).HasColumnName("barcode");
            e.Property(x => x.Urutan).HasColumnName("urutan"); });

        b.Entity<LevelHarga>(e => { e.ToTable("level_harga"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nama).HasColumnName("nama"); e.Property(x => x.Urutan).HasColumnName("urutan"); });

        b.Entity<Pelanggan>(e => { e.ToTable("pelanggan"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Kode).HasColumnName("kode"); e.Property(x => x.Nama).HasColumnName("nama");
            e.Property(x => x.Telepon).HasColumnName("telepon"); e.Property(x => x.Alamat).HasColumnName("alamat");
            e.Property(x => x.LevelHargaId).HasColumnName("level_harga_id");
            e.Property(x => x.LimitKredit).HasColumnName("limit_kredit");
            e.Property(x => x.TempoHari).HasColumnName("tempo_hari");
            e.Property(x => x.Aktif).HasColumnName("aktif");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasOne(x => x.LevelHarga).WithMany().HasForeignKey(x => x.LevelHargaId); });

        b.Entity<AturanHarga>(e => { e.ToTable("aturan_harga"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id");
            e.Property(x => x.LevelHargaId).HasColumnName("level_harga_id");
            e.Property(x => x.PelangganId).HasColumnName("pelanggan_id");
            e.Property(x => x.QtyMinDasar).HasColumnName("qty_min_dasar");
            e.Property(x => x.HargaDasar).HasColumnName("harga_dasar");
            e.Property(x => x.BerlakuMulai).HasColumnName("berlaku_mulai");
            e.Property(x => x.BerlakuSampai).HasColumnName("berlaku_sampai");
            e.Property(x => x.Aktif).HasColumnName("aktif"); });

        b.Entity<Pemasok>(e => { e.ToTable("pemasok"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Kode).HasColumnName("kode"); e.Property(x => x.Nama).HasColumnName("nama");
            e.Property(x => x.Telepon).HasColumnName("telepon"); e.Property(x => x.Alamat).HasColumnName("alamat");
            e.Property(x => x.TempoHari).HasColumnName("tempo_hari"); e.Property(x => x.Aktif).HasColumnName("aktif"); });

        b.Entity<Pembelian>(e => { e.ToTable("pembelian"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nomor).HasColumnName("nomor"); e.Property(x => x.CabangId).HasColumnName("cabang_id");
            e.Property(x => x.PemasokId).HasColumnName("pemasok_id"); e.Property(x => x.Tanggal).HasColumnName("tanggal");
            e.Property(x => x.Status).HasColumnName("status"); e.Property(x => x.JatuhTempo).HasColumnName("jatuh_tempo");
            e.Property(x => x.Total).HasColumnName("total"); e.Property(x => x.Terbayar).HasColumnName("terbayar");
            e.Property(x => x.Catatan).HasColumnName("catatan");
            e.Property(x => x.DibuatOleh).HasColumnName("dibuat_oleh");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasOne(x => x.Pemasok).WithMany().HasForeignKey(x => x.PemasokId);
            e.HasMany(x => x.Baris).WithOne().HasForeignKey(x => x.PembelianId); });

        b.Entity<PembelianBaris>(e => { e.ToTable("pembelian_baris"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PembelianId).HasColumnName("pembelian_id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id");
            e.Property(x => x.SatuanNama).HasColumnName("satuan_nama");
            e.Property(x => x.Faktor).HasColumnName("faktor"); e.Property(x => x.Qty).HasColumnName("qty");
            e.Property(x => x.QtyDasar).HasColumnName("qty_dasar");
            e.Property(x => x.HargaSatuan).HasColumnName("harga_satuan");
            e.Property(x => x.Subtotal).HasColumnName("subtotal");
            e.Property(x => x.BatchKode).HasColumnName("batch_kode");
            e.Property(x => x.Kedaluwarsa).HasColumnName("kedaluwarsa");
            e.HasOne(x => x.Produk).WithMany().HasForeignKey(x => x.ProdukId); });

        b.Entity<Penjualan>(e => { e.ToTable("penjualan"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nomor).HasColumnName("nomor"); e.Property(x => x.CabangId).HasColumnName("cabang_id");
            e.Property(x => x.PelangganId).HasColumnName("pelanggan_id");
            e.Property(x => x.KasirId).HasColumnName("kasir_id"); e.Property(x => x.Waktu).HasColumnName("waktu");
            e.Property(x => x.MetodeBayar).HasColumnName("metode_bayar");
            e.Property(x => x.Subtotal).HasColumnName("subtotal"); e.Property(x => x.Diskon).HasColumnName("diskon");
            e.Property(x => x.Total).HasColumnName("total"); e.Property(x => x.Dibayar).HasColumnName("dibayar");
            e.Property(x => x.Kembalian).HasColumnName("kembalian");
            e.Property(x => x.HppTotal).HasColumnName("hpp_total");
            e.Property(x => x.LabaKotor).HasColumnName("laba_kotor");
            e.Property(x => x.JatuhTempo).HasColumnName("jatuh_tempo");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasOne(x => x.Pelanggan).WithMany().HasForeignKey(x => x.PelangganId);
            e.HasOne(x => x.Kasir).WithMany().HasForeignKey(x => x.KasirId);
            e.HasMany(x => x.Baris).WithOne().HasForeignKey(x => x.PenjualanId); });

        b.Entity<PenjualanBaris>(e => { e.ToTable("penjualan_baris"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PenjualanId).HasColumnName("penjualan_id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id");
            e.Property(x => x.SatuanNama).HasColumnName("satuan_nama");
            e.Property(x => x.Faktor).HasColumnName("faktor"); e.Property(x => x.Qty).HasColumnName("qty");
            e.Property(x => x.QtyDasar).HasColumnName("qty_dasar");
            e.Property(x => x.HargaSatuan).HasColumnName("harga_satuan");
            e.Property(x => x.DiskonBaris).HasColumnName("diskon_baris");
            e.Property(x => x.Subtotal).HasColumnName("subtotal");
            e.Property(x => x.HppDasar).HasColumnName("hpp_dasar");
            e.Property(x => x.LabaKotor).HasColumnName("laba_kotor");
            e.Property(x => x.SumberHarga).HasColumnName("sumber_harga");
            e.HasOne(x => x.Produk).WithMany().HasForeignKey(x => x.ProdukId); });

        b.Entity<Stok>(e => { e.ToTable("stok"); e.HasKey(x => new { x.CabangId, x.ProdukId });
            e.Property(x => x.CabangId).HasColumnName("cabang_id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id");
            e.Property(x => x.QtyDasar).HasColumnName("qty_dasar");
            e.Property(x => x.DiperbaruiPada).HasColumnName("diperbarui_pada");
            e.HasOne(x => x.Produk).WithMany().HasForeignKey(x => x.ProdukId); });

        b.Entity<KartuStok>(e => { e.ToTable("kartu_stok"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CabangId).HasColumnName("cabang_id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id"); e.Property(x => x.Waktu).HasColumnName("waktu");
            e.Property(x => x.Jenis).HasColumnName("jenis");
            e.Property(x => x.ReferensiId).HasColumnName("referensi_id");
            e.Property(x => x.ReferensiNomor).HasColumnName("referensi_nomor");
            e.Property(x => x.QtyMasuk).HasColumnName("qty_masuk");
            e.Property(x => x.QtyKeluar).HasColumnName("qty_keluar");
            e.Property(x => x.SaldoDasar).HasColumnName("saldo_dasar");
            e.Property(x => x.HppDasar).HasColumnName("hpp_dasar");
            e.Property(x => x.Catatan).HasColumnName("catatan"); });

        b.Entity<Opname>(e => { e.ToTable("opname"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Nomor).HasColumnName("nomor"); e.Property(x => x.CabangId).HasColumnName("cabang_id");
            e.Property(x => x.Tanggal).HasColumnName("tanggal"); e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.DibuatOleh).HasColumnName("dibuat_oleh");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada");
            e.HasMany(x => x.Baris).WithOne().HasForeignKey(x => x.OpnameId); });

        b.Entity<OpnameBaris>(e => { e.ToTable("opname_baris"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OpnameId).HasColumnName("opname_id");
            e.Property(x => x.ProdukId).HasColumnName("produk_id");
            e.Property(x => x.QtySistem).HasColumnName("qty_sistem");
            e.Property(x => x.QtyFisik).HasColumnName("qty_fisik");
            e.Property(x => x.Selisih).HasColumnName("selisih");
            e.Property(x => x.NilaiSelisih).HasColumnName("nilai_selisih");
            e.HasOne(x => x.Produk).WithMany().HasForeignKey(x => x.ProdukId); });

        b.Entity<Piutang>(e => { e.ToTable("piutang"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PelangganId).HasColumnName("pelanggan_id");
            e.Property(x => x.PenjualanId).HasColumnName("penjualan_id");
            e.Property(x => x.Tanggal).HasColumnName("tanggal");
            e.Property(x => x.JatuhTempo).HasColumnName("jatuh_tempo");
            e.Property(x => x.Jumlah).HasColumnName("jumlah");
            e.Property(x => x.Terbayar).HasColumnName("terbayar");
            e.Property(x => x.Status).HasColumnName("status");
            e.HasOne(x => x.Pelanggan).WithMany().HasForeignKey(x => x.PelangganId);
            e.HasOne(x => x.Penjualan).WithMany().HasForeignKey(x => x.PenjualanId);
            e.HasMany(x => x.Pembayaran).WithOne().HasForeignKey(x => x.PiutangId); });

        b.Entity<PiutangPembayaran>(e => { e.ToTable("piutang_pembayaran"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PiutangId).HasColumnName("piutang_id");
            e.Property(x => x.Tanggal).HasColumnName("tanggal"); e.Property(x => x.Jumlah).HasColumnName("jumlah");
            e.Property(x => x.Metode).HasColumnName("metode"); e.Property(x => x.Catatan).HasColumnName("catatan");
            e.Property(x => x.DicatatOleh).HasColumnName("dicatat_oleh");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada"); });

        b.Entity<Hutang>(e => { e.ToTable("hutang"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PemasokId).HasColumnName("pemasok_id");
            e.Property(x => x.PembelianId).HasColumnName("pembelian_id");
            e.Property(x => x.Tanggal).HasColumnName("tanggal");
            e.Property(x => x.JatuhTempo).HasColumnName("jatuh_tempo");
            e.Property(x => x.Jumlah).HasColumnName("jumlah");
            e.Property(x => x.Terbayar).HasColumnName("terbayar");
            e.Property(x => x.Status).HasColumnName("status");
            e.HasOne(x => x.Pemasok).WithMany().HasForeignKey(x => x.PemasokId);
            e.HasOne(x => x.Pembelian).WithMany().HasForeignKey(x => x.PembelianId);
            e.HasMany(x => x.Pembayaran).WithOne().HasForeignKey(x => x.HutangId); });

        b.Entity<HutangPembayaran>(e => { e.ToTable("hutang_pembayaran"); e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HutangId).HasColumnName("hutang_id");
            e.Property(x => x.Tanggal).HasColumnName("tanggal"); e.Property(x => x.Jumlah).HasColumnName("jumlah");
            e.Property(x => x.Metode).HasColumnName("metode"); e.Property(x => x.Catatan).HasColumnName("catatan");
            e.Property(x => x.DicatatOleh).HasColumnName("dicatat_oleh");
            e.Property(x => x.DibuatPada).HasColumnName("dibuat_pada"); });
    }
}
