namespace Grosira.Api.Dtos;

// ---------- Auth ----------
public record MasukRequest(string Username, string Password);
public record MasukResponse(string Token, DateTimeOffset Kedaluwarsa, PenggunaDto Pengguna);
public record PenggunaDto(Guid Id, string Nama, string Username, string Peran, Guid CabangId, string CabangNama);

/// <summary>Dipakai untuk mengisi saringan "kasir" pada laporan — hanya nama dan peran.</summary>
public record PenggunaRingkasDto(Guid Id, string Nama, string Peran, bool Aktif);

public record BuatPenggunaRequest(string Nama, string Username, string KataSandi, string Peran, bool Aktif);
public record UbahPenggunaRequest(string Nama, string Peran, bool Aktif);
public record GantiSandiRequest(string KataSandiBaru);

// ---------- Cabang & Gudang ----------
public record CabangRingkasDto(Guid Id, string Kode, string Nama);

public record GudangDto(Guid Id, string Kode, string Nama, string? Alamat,
    Guid CabangId, string CabangNama, bool Aktif);

public record SimpanGudangRequest(string Kode, string Nama, string? Alamat, Guid CabangId, bool Aktif);

// ---------- Kategori ----------
public record KategoriDto(Guid Id, string Nama);
public record SimpanKategoriRequest(string Nama);

// ---------- Pemasok ----------
public record PemasokDto(Guid Id, string Kode, string Nama, string? Telepon, string? Alamat,
    int TempoHari, bool Aktif);

public record SimpanPemasokRequest(string Kode, string Nama, string? Telepon, string? Alamat,
    int TempoHari, bool Aktif);

// ---------- Produk ----------
/// <summary>
/// Id hanya terisi saat dibaca dari server; permintaan simpan produk boleh
/// mengirimnya kosong. Dipakai aturan harga untuk menunjuk satuan tertentu.
/// </summary>
public record SatuanDto(string Nama, decimal Faktor, string? Barcode, int Urutan, Guid? Id = null);

public record ProdukDto(
    Guid Id, string Kode, string? Barcode, string Nama, string? Kategori, Guid? KategoriId,
    string SatuanDasar, decimal HargaJualDasar, decimal HargaMinimum, decimal HargaPokokRata,
    decimal TitikPesanUlang, decimal StokDasar, bool Aktif, List<SatuanDto> Satuan);

public record SimpanProdukRequest(
    string Kode, string? Barcode, string Nama, Guid? KategoriId, string SatuanDasar,
    decimal HargaJualDasar, decimal HargaMinimum, decimal TitikPesanUlang, bool Aktif,
    List<SatuanDto> Satuan);

// ---------- Harga ----------
public record CekHargaRequest(Guid ProdukId, decimal Qty, string SatuanNama, Guid? PelangganId);
public record CekHargaResponse(decimal HargaSatuan, decimal HargaDasar, decimal QtyDasar,
    string Sumber, bool KenaHargaMinimum);

// ---------- Penjualan ----------
public record BarisPenjualanRequest(Guid ProdukId, string SatuanNama, decimal Qty,
    decimal? HargaSatuanManual, decimal DiskonBaris);

public record BuatPenjualanRequest(
    Guid? PelangganId,
    string MetodeBayar,               // Tunai | QRIS | Transfer | Tempo
    decimal Diskon,
    decimal Dibayar,
    string? IdempotencyKey,           // dikirim perangkat, mencegah dobel saat sinkron offline
    DateTimeOffset? WaktuPerangkat,
    List<BarisPenjualanRequest> Baris);

public record BarisPenjualanDto(string Produk, string SatuanNama, decimal Qty,
    decimal HargaSatuan, decimal DiskonBaris, decimal Subtotal, decimal LabaKotor, string? SumberHarga);

public record PenjualanDto(Guid Id, string Nomor, DateTimeOffset Waktu, string? Pelanggan,
    string Kasir, string MetodeBayar, decimal Subtotal, decimal Diskon, decimal Total,
    decimal Dibayar, decimal Kembalian, decimal LabaKotor, DateOnly? JatuhTempo,
    List<BarisPenjualanDto> Baris, string Status, string? AlasanBatal);

public record BatalkanPenjualanRequest(string Alasan);

// ---------- Pelanggan ----------
public record PelangganDto(Guid Id, string Kode, string Nama, string? Telepon, string? Alamat,
    string? LevelHarga, Guid? LevelHargaId, decimal LimitKredit, int TempoHari,
    decimal SisaPiutang, decimal SisaLimit, bool Aktif);

public record SimpanPelangganRequest(string Kode, string Nama, string? Telepon, string? Alamat,
    Guid? LevelHargaId, decimal LimitKredit, int TempoHari, bool Aktif);

// ---------- Pembelian ----------
public record BarisPembelianRequest(Guid ProdukId, string SatuanNama, decimal Qty,
    decimal HargaSatuan, string? BatchKode, DateOnly? Kedaluwarsa);

public record BuatPembelianRequest(Guid PemasokId, DateOnly? Tanggal, string? Catatan,
    List<BarisPembelianRequest> Baris);

public record PembelianDto(Guid Id, string Nomor, string Pemasok, DateOnly Tanggal,
    string Status, decimal Total, DateOnly? JatuhTempo);

// ---------- Piutang ----------
public record PiutangDto(Guid Id, string Pelanggan, string? Telepon, string NomorNota,
    DateOnly Tanggal, DateOnly JatuhTempo, decimal Jumlah, decimal Terbayar, decimal Sisa,
    int HariLewat, string Ember);

public record BayarPiutangRequest(decimal Jumlah, string Metode, string? Catatan);

public record RingkasanUmurPiutang(string Ember, int Jumlah, decimal Nilai);

// ---------- Hutang ----------
public record HutangDto(Guid Id, string Pemasok, string? Telepon, string NomorPembelian,
    DateOnly Tanggal, DateOnly JatuhTempo, decimal Jumlah, decimal Terbayar, decimal Sisa,
    int HariLewat, string Ember);

public record BayarHutangRequest(decimal Jumlah, string Metode, string? Catatan);

public record RingkasanUmurHutang(string Ember, int Jumlah, decimal Nilai);

// ---------- Opname ----------
public record BarisOpnameRequest(Guid ProdukId, decimal QtyFisik);
public record BuatOpnameRequest(List<BarisOpnameRequest> Baris);
public record HasilOpnameDto(Guid Id, string Nomor, DateOnly Tanggal, decimal NilaiSelisihTotal,
    decimal PersenSelisih, List<BarisHasilOpnameDto> Baris);
public record BarisHasilOpnameDto(string Produk, decimal QtySistem, decimal QtyFisik,
    decimal Selisih, decimal NilaiSelisih);

// ---------- Laporan ----------
// Omzet dan LabaKotor adalah angka kotor (sebelum retur). Retur dipisahkan
// sebagai kolomnya sendiri supaya pemilik melihat berapa yang kembali,
// bukan hanya hasil akhirnya.
public record RingkasanHarianDto(DateOnly Tanggal, int JumlahNota, decimal Omzet,
    decimal LabaKotor, decimal Tunai, decimal NonTunai, decimal Tempo,
    decimal Retur, decimal OmzetBersih, decimal LabaBersih);

public record LabaProdukDto(string Produk, decimal QtyTerjual, string SatuanDasar,
    decimal Omzet, decimal Hpp, decimal LabaKotor, decimal MarginPersen,
    decimal QtyDiretur, decimal NilaiRetur);

public record StokMenipisDto(Guid ProdukId, string Kode, string Nama, decimal StokDasar,
    string SatuanDasar, decimal TitikPesanUlang, decimal UsulanBeliDasar);

public record DasborDto(decimal OmzetHariIni, decimal LabaHariIni, int NotaHariIni,
    decimal PiutangTerbuka, decimal PiutangLewatTempo,
    decimal HutangTerbuka, decimal HutangLewatTempo, int ProdukMenipis,
    decimal ReturHariIni, decimal OmzetBersihHariIni, decimal LabaBersihHariIni);

public record MetodeBayarDto(string Metode, int JumlahNota, decimal Nilai);

public record OmzetKategoriDto(string Kategori, decimal Omzet, decimal LabaKotor);

public record JamSibukDto(int Jam, int JumlahNota, decimal Omzet);

public record PelangganTeratasDto(string Pelanggan, int JumlahNota, decimal Omzet, decimal LabaKotor);

// ---------- Shift kasir ----------
public record BukaShiftRequest(decimal ModalAwal, string? Catatan);
public record TutupShiftRequest(decimal KasFisik, string? Catatan);

/// <summary>
/// Hitungan kas sebuah shift. Dipakai dua kali: sebagai pratinjau sebelum
/// shift ditutup, dan sebagai cuplikan tetap setelah ditutup.
/// </summary>
public record RingkasanShiftDto(
    Guid Id, string Nomor, string Kasir, DateTimeOffset DibukaPada, DateTimeOffset? DitutupPada,
    string Status, decimal ModalAwal,
    int JumlahNota, decimal PenjualanTunai, decimal PenjualanNontunai, decimal PenjualanTempo,
    decimal SetoranPiutang, decimal ReturTunai, decimal KasMasuk, decimal KasKeluar,
    decimal KasSistem, decimal? KasFisik, decimal? Selisih,
    string? CatatanBuka, string? CatatanTutup);

// ---------- Mutasi kas di luar penjualan ----------
public record CatatKasRequest(string Jenis, string Kategori, decimal Jumlah, string Keterangan);

public record KasMutasiDto(Guid Id, string Nomor, DateTimeOffset Waktu, string Jenis,
    string Kategori, decimal Jumlah, string Keterangan, string Pencatat, bool DalamShift);

// ---------- Retur ----------
/// <summary>Satu baris nota beserta sisa kuantitas yang masih boleh diretur.</summary>
public record BarisSumberReturDto(Guid BarisId, Guid ProdukId, string Produk, string SatuanNama,
    decimal Qty, decimal QtyDiretur, decimal SisaQty, decimal HargaSatuan);

public record SumberReturPenjualanDto(Guid PenjualanId, string Nomor, DateTimeOffset Waktu,
    string? Pelanggan, string MetodeBayar, decimal Total, decimal SisaPiutang,
    List<BarisSumberReturDto> Baris);

public record SumberReturPembelianDto(Guid PembelianId, string Nomor, string Pemasok,
    DateOnly Tanggal, string Status, decimal Total, decimal SisaHutang,
    List<BarisSumberReturDto> Baris);

public record BarisReturRequest(Guid BarisId, decimal Qty);

public record BuatReturPenjualanRequest(Guid PenjualanId, string? Alasan, List<BarisReturRequest> Baris);
public record BuatReturPembelianRequest(Guid PembelianId, string? Alasan, List<BarisReturRequest> Baris);

public record BarisReturDto(string Produk, string SatuanNama, decimal Qty,
    decimal HargaSatuan, decimal Subtotal);

public record ReturPenjualanDto(Guid Id, string Nomor, string NomorNota, DateTimeOffset Waktu,
    string? Pelanggan, string? Alasan, decimal Total, decimal LabaKoreksi,
    decimal MengurangiPiutang, decimal DikembalikanTunai, List<BarisReturDto> Baris);

public record ReturPembelianDto(Guid Id, string Nomor, string NomorPembelian, string Pemasok,
    DateOnly Tanggal, string? Alasan, decimal Total, decimal MengurangiHutang,
    List<BarisReturDto> Baris);

// ---------- Kelola harga ----------
public record LevelHargaDto(Guid Id, string Nama, int Urutan, int JumlahAturan);
public record SimpanLevelHargaRequest(string Nama, int Urutan);

/// <summary>
/// Satu aturan harga apa adanya. HargaDasar selalu per satuan dasar;
/// HargaSatuan adalah angka yang sama dikalikan faktor, yaitu bentuk yang
/// dibaca dan diketik orang ("Rp 150.000 per dus").
/// </summary>
public record AturanHargaDto(
    Guid Id, Guid ProdukId, string Produk, string SatuanDasar,
    Guid? SatuanId, string? SatuanNama, decimal Faktor,
    Guid? LevelHargaId, string? LevelHarga,
    Guid? PelangganId, string? Pelanggan,
    decimal QtyMinDasar, decimal QtyMinSatuan,
    decimal HargaDasar, decimal HargaSatuan,
    DateOnly? BerlakuMulai, DateOnly? BerlakuSampai, bool Aktif);

/// <summary>
/// Qty dan harga dikirim dalam satuan yang dipilih, bukan satuan dasar —
/// yang mengetik memikirkan "1 dus", bukan "24 pcs". Pembagian ke satuan
/// dasar dikerjakan server supaya tidak ada dua tempat yang membulatkan.
/// </summary>
public record SimpanAturanHargaRequest(
    Guid ProdukId, Guid? SatuanId, Guid? LevelHargaId, Guid? PelangganId,
    decimal QtyMinSatuan, decimal HargaSatuan,
    DateOnly? BerlakuMulai, DateOnly? BerlakuSampai, bool Aktif);

/// <summary>Perbandingan harga tiap satuan pada satu kuantitas, untuk pratinjau.</summary>
public record SimulasiHargaBarisDto(string SatuanNama, decimal Faktor, decimal Qty,
    decimal HargaSatuan, decimal HargaPerSatuanDasar, string Sumber, bool KenaHargaMinimum);

// ---------- Penerimaan barang ----------
public record BarisPembelianDto(Guid BarisId, Guid ProdukId, string Produk, string SatuanNama,
    decimal Faktor, decimal Qty, decimal QtyDiterima, decimal SisaQty,
    decimal HargaSatuan, decimal Subtotal, string? BatchKode, DateOnly? Kedaluwarsa);

public record PembelianDetailDto(Guid Id, string Nomor, Guid PemasokId, string Pemasok,
    DateOnly Tanggal, string Status, decimal Total, DateOnly? JatuhTempo, string? Catatan,
    string? AlasanBatal, bool BisaDiubah, List<BarisPembelianDto> Baris,
    List<PenerimaanDto> Penerimaan);

public record UbahPembelianRequest(Guid PemasokId, DateOnly? Tanggal, string? Catatan,
    List<BarisPembelianRequest> Baris);

public record BatalkanPembelianRequest(string Alasan);

public record BarisTerimaRequest(Guid BarisId, decimal Qty, string? BatchKode, DateOnly? Kedaluwarsa);

public record TerimaPembelianRequest(DateOnly? Tanggal, string? NomorSuratJalan, string? Catatan,
    List<BarisTerimaRequest> Baris);

public record BarisPenerimaanDto(string Produk, string SatuanNama, decimal Qty,
    decimal HargaSatuan, decimal Subtotal);

public record PenerimaanDto(Guid Id, string Nomor, string NomorPembelian, string Pemasok,
    DateOnly Tanggal, string? NomorSuratJalan, decimal Total, string? Catatan,
    List<BarisPenerimaanDto> Baris);

// ---------- Pengiriman (surat jalan) ----------
/// <summary>Satu baris nota beserta sisa kuantitas yang belum pernah dikirim.</summary>
public record BarisSumberKirimDto(Guid BarisId, Guid ProdukId, string Produk, string SatuanNama,
    decimal Faktor, decimal Qty, decimal QtyDikirim, decimal SisaQty);

public record SumberPengirimanDto(Guid PenjualanId, string Nomor, DateTimeOffset Waktu,
    string? Pelanggan, string? Alamat, decimal Total, List<BarisSumberKirimDto> Baris);

public record BuatPengirimanRequest(Guid PenjualanId, DateOnly? Tanggal, string? AlamatKirim,
    string? Sopir, string? Kendaraan, string? Catatan, List<BarisReturRequest> Baris);

public record UbahStatusPengirimanRequest(string Status, string? Penerima, string? Catatan);

public record BatalkanPengirimanRequest(string Alasan);

public record BarisPengirimanDto(string Produk, string SatuanNama, decimal Qty);

public record PengirimanDto(Guid Id, string Nomor, Guid PenjualanId, string NomorNota,
    DateOnly Tanggal, string Status, string? Pelanggan, string? Telepon, string? AlamatKirim,
    string? Sopir, string? Kendaraan, string? Catatan, string? Penerima,
    DateTimeOffset? DikirimPada, DateTimeOffset? DiterimaPada, string? AlasanBatal,
    string Cabang, List<BarisPengirimanDto> Baris);

/// <summary>Nota yang barangnya belum seluruhnya dibuatkan surat jalan.</summary>
public record NotaBelumKirimDto(Guid PenjualanId, string Nomor, DateTimeOffset Waktu,
    string? Pelanggan, string? Alamat, decimal Total, decimal SisaBarisBelumKirim);
