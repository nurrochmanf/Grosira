namespace Grosira.Api.Domain;

public class Cabang
{
    public Guid Id { get; set; }
    public string Kode { get; set; } = "";
    public string Nama { get; set; } = "";
    public string? Alamat { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTimeOffset DibuatPada { get; set; }
}

public class Gudang
{
    public Guid Id { get; set; }
    public Guid CabangId { get; set; }
    public string Kode { get; set; } = "";
    public string Nama { get; set; } = "";
    public string? Alamat { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTimeOffset DibuatPada { get; set; }
    public Cabang? Cabang { get; set; }
}

public class Pengguna
{
    public Guid Id { get; set; }
    public Guid CabangId { get; set; }
    public string Nama { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Peran { get; set; } = "Kasir";     // Pemilik | Kasir | Gudang | Admin
    public bool Aktif { get; set; } = true;
    public DateTimeOffset DibuatPada { get; set; }
    public Cabang? Cabang { get; set; }
}

public class Kategori
{
    public Guid Id { get; set; }
    public string Nama { get; set; } = "";
}

public class Produk
{
    public Guid Id { get; set; }
    public string Kode { get; set; } = "";
    public string? Barcode { get; set; }
    public string Nama { get; set; } = "";
    public Guid? KategoriId { get; set; }
    public string SatuanDasar { get; set; } = "pcs";
    public decimal HargaPokokRata { get; set; }
    public decimal HargaJualDasar { get; set; }
    public decimal HargaMinimum { get; set; }
    public decimal TitikPesanUlang { get; set; }
    public bool PakaiBatch { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTimeOffset DibuatPada { get; set; }

    public Kategori? Kategori { get; set; }
    public List<ProdukSatuan> Satuan { get; set; } = new();
}

public class ProdukSatuan
{
    public Guid Id { get; set; }
    public Guid ProdukId { get; set; }
    public string Nama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public string? Barcode { get; set; }
    public int Urutan { get; set; }
    public Produk? Produk { get; set; }
}

public class LevelHarga
{
    public Guid Id { get; set; }
    public string Nama { get; set; } = "";
    public int Urutan { get; set; }
}

public class Pelanggan
{
    public Guid Id { get; set; }
    public string Kode { get; set; } = "";
    public string Nama { get; set; } = "";
    public string? Telepon { get; set; }
    public string? Alamat { get; set; }
    public Guid? LevelHargaId { get; set; }
    public decimal LimitKredit { get; set; }
    public int TempoHari { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTimeOffset DibuatPada { get; set; }
    public LevelHarga? LevelHarga { get; set; }
}

public class AturanHarga
{
    public Guid Id { get; set; }
    public Guid ProdukId { get; set; }
    public Guid? LevelHargaId { get; set; }
    public Guid? PelangganId { get; set; }
    /// <summary>Satuan yang harus dipakai agar aturan ini berlaku. NULL = satuan apa pun.</summary>
    public Guid? SatuanId { get; set; }
    public decimal QtyMinDasar { get; set; }
    public decimal HargaDasar { get; set; }
    public DateOnly? BerlakuMulai { get; set; }
    public DateOnly? BerlakuSampai { get; set; }
    public bool Aktif { get; set; } = true;
}

public class Pemasok
{
    public Guid Id { get; set; }
    public string Kode { get; set; } = "";
    public string Nama { get; set; } = "";
    public string? Telepon { get; set; }
    public string? Alamat { get; set; }
    public int TempoHari { get; set; }
    public bool Aktif { get; set; } = true;
}

public class Pembelian
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PemasokId { get; set; }
    public DateOnly Tanggal { get; set; }
    public string Status { get; set; } = "Draft";   // Draft | Dipesan | Sebagian | Diterima | Batal
    public DateOnly? JatuhTempo { get; set; }
    public decimal Total { get; set; }
    public decimal Terbayar { get; set; }
    public string? Catatan { get; set; }
    public string? AlasanBatal { get; set; }
    public Guid? DibatalkanOleh { get; set; }
    public DateTimeOffset? DibatalkanPada { get; set; }
    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Pemasok? Pemasok { get; set; }
    public List<PembelianBaris> Baris { get; set; } = new();
}

public class PembelianBaris
{
    public Guid Id { get; set; }
    public Guid PembelianId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    /// <summary>Berapa yang sudah benar-benar tiba dari baris ini, dalam satuan pesanan.</summary>
    public decimal QtyDiterima { get; set; }
    public decimal QtyDasarDiterima { get; set; }
    public decimal HargaSatuan { get; set; }
    public decimal Subtotal { get; set; }
    public string? BatchKode { get; set; }
    public DateOnly? Kedaluwarsa { get; set; }
    public Produk? Produk { get; set; }
}

public class Penjualan
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid? PelangganId { get; set; }
    public Guid KasirId { get; set; }
    public DateTimeOffset Waktu { get; set; }
    public string MetodeBayar { get; set; } = "Tunai";   // Tunai | QRIS | Transfer | Tempo
    public decimal Subtotal { get; set; }
    public decimal Diskon { get; set; }
    public decimal Total { get; set; }
    public decimal Dibayar { get; set; }
    public decimal Kembalian { get; set; }
    public decimal HppTotal { get; set; }
    public decimal LabaKotor { get; set; }
    public DateOnly? JatuhTempo { get; set; }
    public string Status { get; set; } = "Selesai";
    public string? IdempotencyKey { get; set; }
    public Guid? ShiftId { get; set; }
    public string? AlasanBatal { get; set; }
    public Guid? DibatalkanOleh { get; set; }
    public DateTimeOffset? DibatalkanPada { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Pelanggan? Pelanggan { get; set; }
    public Pengguna? Kasir { get; set; }
    public List<PenjualanBaris> Baris { get; set; } = new();
}

public class PenjualanBaris
{
    public Guid Id { get; set; }
    public Guid PenjualanId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    public decimal HargaSatuan { get; set; }
    public decimal DiskonBaris { get; set; }
    public decimal Subtotal { get; set; }
    public decimal HppDasar { get; set; }
    public decimal LabaKotor { get; set; }
    public string? SumberHarga { get; set; }
    public Produk? Produk { get; set; }
}

public class Stok
{
    public Guid CabangId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal QtyDasar { get; set; }
    public DateTimeOffset DiperbaruiPada { get; set; }
    public Produk? Produk { get; set; }
}

public class KartuStok
{
    public long Id { get; set; }
    public Guid CabangId { get; set; }
    public Guid ProdukId { get; set; }
    public DateTimeOffset Waktu { get; set; }
    public string Jenis { get; set; } = "Penyesuaian";
    public Guid? ReferensiId { get; set; }
    public string? ReferensiNomor { get; set; }
    public decimal QtyMasuk { get; set; }
    public decimal QtyKeluar { get; set; }
    public decimal SaldoDasar { get; set; }
    public decimal HppDasar { get; set; }
    public string? Catatan { get; set; }
}

public class Opname
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public DateOnly Tanggal { get; set; }
    public string Status { get; set; } = "Draft";
    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }
    public List<OpnameBaris> Baris { get; set; } = new();
}

public class OpnameBaris
{
    public Guid Id { get; set; }
    public Guid OpnameId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal QtySistem { get; set; }
    public decimal QtyFisik { get; set; }
    public decimal Selisih { get; set; }
    public decimal NilaiSelisih { get; set; }
    public Produk? Produk { get; set; }
}

public class Piutang
{
    public Guid Id { get; set; }
    public Guid PelangganId { get; set; }
    public Guid PenjualanId { get; set; }
    public DateOnly Tanggal { get; set; }
    public DateOnly JatuhTempo { get; set; }
    public decimal Jumlah { get; set; }
    public decimal Terbayar { get; set; }
    public string Status { get; set; } = "Terbuka";
    public Pelanggan? Pelanggan { get; set; }
    public Penjualan? Penjualan { get; set; }
    public List<PiutangPembayaran> Pembayaran { get; set; } = new();
}

public class PiutangPembayaran
{
    public Guid Id { get; set; }
    public Guid PiutangId { get; set; }
    public DateOnly Tanggal { get; set; }
    public decimal Jumlah { get; set; }
    public string Metode { get; set; } = "Tunai";
    public string? Catatan { get; set; }
    public Guid? DicatatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }
}

public class Hutang
{
    public Guid Id { get; set; }
    public Guid PemasokId { get; set; }
    public Guid PembelianId { get; set; }
    /// <summary>Kedatangan barang yang melahirkan tagihan ini. NULL pada hutang lama.</summary>
    public Guid? PenerimaanId { get; set; }
    public DateOnly Tanggal { get; set; }
    public DateOnly JatuhTempo { get; set; }
    public decimal Jumlah { get; set; }
    public decimal Terbayar { get; set; }
    public string Status { get; set; } = "Terbuka";
    public Pemasok? Pemasok { get; set; }
    public Pembelian? Pembelian { get; set; }
    public Penerimaan? Penerimaan { get; set; }
    public List<HutangPembayaran> Pembayaran { get; set; } = new();
}

public class HutangPembayaran
{
    public Guid Id { get; set; }
    public Guid HutangId { get; set; }
    public DateOnly Tanggal { get; set; }
    public decimal Jumlah { get; set; }
    public string Metode { get; set; } = "Tunai";
    public string? Catatan { get; set; }
    public Guid? DicatatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }
}

/// <summary>Satu periode jaga kasir: dari modal awal sampai kas dihitung dan diserahkan.</summary>
public class ShiftKasir
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PenggunaId { get; set; }
    public DateTimeOffset DibukaPada { get; set; }
    public DateTimeOffset? DitutupPada { get; set; }
    public decimal ModalAwal { get; set; }

    public decimal? KasSistem { get; set; }
    public decimal? KasFisik { get; set; }
    public decimal? Selisih { get; set; }

    public int JumlahNota { get; set; }
    public decimal PenjualanTunai { get; set; }
    public decimal PenjualanNontunai { get; set; }
    public decimal PenjualanTempo { get; set; }
    public decimal SetoranPiutang { get; set; }
    public decimal ReturTunai { get; set; }
    public decimal KasMasuk { get; set; }
    public decimal KasKeluar { get; set; }

    public string? CatatanBuka { get; set; }
    public string? CatatanTutup { get; set; }
    public Guid? DitutupOleh { get; set; }
    public string Status { get; set; } = "Terbuka";     // Terbuka | Ditutup

    public Pengguna? Pengguna { get; set; }
}

/// <summary>Uang keluar-masuk laci yang bukan berasal dari penjualan.</summary>
public class KasMutasi
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid? ShiftId { get; set; }
    public DateTimeOffset Waktu { get; set; }
    public string Jenis { get; set; } = "Keluar";      // Masuk | Keluar
    public string Kategori { get; set; } = "Lainnya";  // Operasional | Kasbon | Setoran | Modal | Lainnya
    public decimal Jumlah { get; set; }
    public string Keterangan { get; set; } = "";
    public Guid? DicatatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Pengguna? Pencatat { get; set; }
}

public class ReturPenjualan
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PenjualanId { get; set; }
    public Guid? ShiftId { get; set; }
    public DateTimeOffset Waktu { get; set; }
    public string? Alasan { get; set; }

    public decimal Total { get; set; }
    public decimal HppTotal { get; set; }
    public decimal LabaKoreksi { get; set; }
    public decimal MengurangiPiutang { get; set; }
    public decimal DikembalikanTunai { get; set; }

    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Penjualan? Penjualan { get; set; }
    public List<ReturPenjualanBaris> Baris { get; set; } = new();
}

public class ReturPenjualanBaris
{
    public Guid Id { get; set; }
    public Guid ReturId { get; set; }
    public Guid PenjualanBarisId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    public decimal HargaSatuan { get; set; }
    public decimal Subtotal { get; set; }
    public decimal HppDasar { get; set; }
    public decimal LabaKoreksi { get; set; }
    public Produk? Produk { get; set; }
}

public class ReturPembelian
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PembelianId { get; set; }
    public Guid PemasokId { get; set; }
    public DateOnly Tanggal { get; set; }
    public string? Alasan { get; set; }

    public decimal Total { get; set; }
    public decimal MengurangiHutang { get; set; }

    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Pemasok? Pemasok { get; set; }
    public Pembelian? Pembelian { get; set; }
    public List<ReturPembelianBaris> Baris { get; set; } = new();
}

public class ReturPembelianBaris
{
    public Guid Id { get; set; }
    public Guid ReturId { get; set; }
    public Guid PembelianBarisId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    public decimal HargaSatuan { get; set; }
    public decimal Subtotal { get; set; }
    public Produk? Produk { get; set; }
}

// ------------------------------------------------------------
// Penerimaan barang: satu kedatangan atas sebuah pesanan pembelian.
// Satu pesanan boleh datang berkali-kali, dan tiap kedatangan melahirkan
// hutangnya sendiri karena kewajiban bayar mengikuti barang yang tiba.
// ------------------------------------------------------------
public class Penerimaan
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PembelianId { get; set; }
    public DateOnly Tanggal { get; set; }
    /// <summary>Nomor surat jalan pemasok, untuk mencocokkan dengan kertas dari sopir.</summary>
    public string? NomorSuratJalan { get; set; }
    public decimal Total { get; set; }
    public string? Catatan { get; set; }
    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Pembelian? Pembelian { get; set; }
    public List<PenerimaanBaris> Baris { get; set; } = new();
}

public class PenerimaanBaris
{
    public Guid Id { get; set; }
    public Guid PenerimaanId { get; set; }
    public Guid PembelianBarisId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    public decimal HargaSatuan { get; set; }
    public decimal Subtotal { get; set; }
    public string? BatchKode { get; set; }
    public DateOnly? Kedaluwarsa { get; set; }
    public Produk? Produk { get; set; }
}

// ------------------------------------------------------------
// Surat jalan: bukti barang berpindah tangan ke pelanggan.
// Tidak menyentuh stok - barang sudah keluar saat nota dibuat.
// ------------------------------------------------------------
public class Pengiriman
{
    public Guid Id { get; set; }
    public string Nomor { get; set; } = "";
    public Guid CabangId { get; set; }
    public Guid PenjualanId { get; set; }
    public DateOnly Tanggal { get; set; }
    public string Status { get; set; } = "Disiapkan";  // Disiapkan | Dikirim | Diterima | Batal
    public string? AlamatKirim { get; set; }
    public string? Sopir { get; set; }
    public string? Kendaraan { get; set; }
    public string? Catatan { get; set; }

    public DateTimeOffset? DikirimPada { get; set; }
    public DateTimeOffset? DiterimaPada { get; set; }
    /// <summary>Nama orang yang menerima di tempat; sering bukan pemilik toko.</summary>
    public string? Penerima { get; set; }

    public string? AlasanBatal { get; set; }
    public Guid? DibatalkanOleh { get; set; }
    public DateTimeOffset? DibatalkanPada { get; set; }

    public Guid? DibuatOleh { get; set; }
    public DateTimeOffset DibuatPada { get; set; }

    public Penjualan? Penjualan { get; set; }
    public List<PengirimanBaris> Baris { get; set; } = new();
}

public class PengirimanBaris
{
    public Guid Id { get; set; }
    public Guid PengirimanId { get; set; }
    public Guid PenjualanBarisId { get; set; }
    public Guid ProdukId { get; set; }
    public string SatuanNama { get; set; } = "pcs";
    public decimal Faktor { get; set; } = 1;
    public decimal Qty { get; set; }
    public decimal QtyDasar { get; set; }
    public Produk? Produk { get; set; }
}
