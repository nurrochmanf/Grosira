using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/laporan")]
public class LaporanController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public LaporanController(GrosiraDbContext db) => _db = db;

    /// <summary>Angka yang pemilik ingin lihat begitu membuka aplikasi.</summary>
    [HttpGet("dasbor")]
    public async Task<ActionResult<DasborDto>> Dasbor(CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var hariIni = DateOnly.FromDateTime(DateTime.Today);
        var (awalHari, akhirHari) = Rentang(hariIni, hariIni);

        var hariIniData = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == cabangId && p.Status == "Selesai"
                        && p.Waktu >= awalHari && p.Waktu < akhirHari)
            .Select(p => new { p.Total, p.LabaKotor })
            .ToListAsync(ct);

        // Retur dihitung pada hari retur itu terjadi, bukan hari notanya dibuat.
        var returHariIni = await _db.ReturPenjualan.AsNoTracking()
            .Where(r => r.CabangId == cabangId && r.Waktu >= awalHari && r.Waktu < akhirHari)
            .Select(r => new { r.Total, r.LabaKoreksi })
            .ToListAsync(ct);

        var piutangTerbuka = await _db.Piutang.AsNoTracking()
            .Where(p => p.Status == "Terbuka").SumAsync(p => (decimal?)(p.Jumlah - p.Terbayar), ct) ?? 0;

        var piutangLewat = await _db.Piutang.AsNoTracking()
            .Where(p => p.Status == "Terbuka" && p.JatuhTempo < hariIni)
            .SumAsync(p => (decimal?)(p.Jumlah - p.Terbayar), ct) ?? 0;

        var hutangTerbuka = await _db.Hutang.AsNoTracking()
            .Where(h => h.Status == "Terbuka").SumAsync(h => (decimal?)(h.Jumlah - h.Terbayar), ct) ?? 0;

        var hutangLewat = await _db.Hutang.AsNoTracking()
            .Where(h => h.Status == "Terbuka" && h.JatuhTempo < hariIni)
            .SumAsync(h => (decimal?)(h.Jumlah - h.Terbayar), ct) ?? 0;

        var menipis = await _db.Stok.AsNoTracking().Include(s => s.Produk)
            .CountAsync(s => s.CabangId == cabangId && s.Produk!.Aktif
                             && s.Produk.TitikPesanUlang > 0 && s.QtyDasar <= s.Produk.TitikPesanUlang, ct);

        var omzet = hariIniData.Sum(x => x.Total);
        var laba = hariIniData.Sum(x => x.LabaKotor);
        var retur = returHariIni.Sum(x => x.Total);
        var labaRetur = returHariIni.Sum(x => x.LabaKoreksi);

        return Ok(new DasborDto(
            omzet, laba, hariIniData.Count,
            piutangTerbuka, piutangLewat, hutangTerbuka, hutangLewat, menipis,
            retur, omzet - retur, laba - labaRetur));
    }

    /// <summary>
    /// Rekap harian — menggantikan pekerjaan rekap manual malam hari.
    /// Omzet dan laba kotor adalah angka sebelum retur; nilai retur berdiri
    /// sebagai kolomnya sendiri supaya terlihat berapa yang kembali, lalu
    /// angka bersihnya menyusul. Saringan <paramref name="penggunaId"/>
    /// mempersempit ke nota yang dibuat satu kasir.
    /// </summary>
    [HttpGet("harian")]
    public async Task<ActionResult<List<RingkasanHarianDto>>> Harian(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, [FromQuery] Guid? penggunaId,
        CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 13);

        var data = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == cabangId && p.Status == "Selesai" && p.Waktu >= mulai && p.Waktu < akhir
                        && (penggunaId == null || p.KasirId == penggunaId))
            .Select(p => new { p.Waktu, p.Total, p.LabaKotor, p.MetodeBayar })
            .ToListAsync(ct);

        // Retur mengikuti kasir nota aslinya, bukan petugas yang melayani
        // pengembaliannya — supaya koreksinya jatuh pada penjualan yang dibatalkan.
        var retur = await _db.ReturPenjualan.AsNoTracking()
            .Where(r => r.CabangId == cabangId && r.Waktu >= mulai && r.Waktu < akhir)
            .Join(_db.Penjualan, r => r.PenjualanId, p => p.Id,
                  (r, p) => new { r.Waktu, r.Total, r.LabaKoreksi, p.KasirId })
            .Where(x => penggunaId == null || x.KasirId == penggunaId)
            .Select(x => new { x.Waktu, x.Total, x.LabaKoreksi })
            .ToListAsync(ct);

        var perHariRetur = retur
            .GroupBy(r => DateOnly.FromDateTime(r.Waktu.LocalDateTime.Date))
            .ToDictionary(g => g.Key, g => new { Nilai = g.Sum(x => x.Total), Laba = g.Sum(x => x.LabaKoreksi) });

        var perHariJual = data
            .GroupBy(p => DateOnly.FromDateTime(p.Waktu.LocalDateTime.Date))
            .ToDictionary(g => g.Key, g => g.ToList());

        // Hari yang hanya berisi retur tetap muncul, karena uangnya memang bergerak hari itu.
        var hasil = perHariJual.Keys.Union(perHariRetur.Keys)
            .OrderByDescending(t => t)
            .Select(t =>
            {
                var nota = perHariJual.TryGetValue(t, out var n) ? n : new();
                var r = perHariRetur.TryGetValue(t, out var v) ? v : null;
                var omzet = nota.Sum(x => x.Total);
                var laba = nota.Sum(x => x.LabaKotor);
                var nilaiRetur = r?.Nilai ?? 0;

                return new RingkasanHarianDto(
                    t, nota.Count, omzet, laba,
                    nota.Where(x => x.MetodeBayar == "Tunai").Sum(x => x.Total),
                    nota.Where(x => x.MetodeBayar is "QRIS" or "Transfer").Sum(x => x.Total),
                    nota.Where(x => x.MetodeBayar == "Tempo").Sum(x => x.Total),
                    nilaiRetur, omzet - nilaiRetur, laba - (r?.Laba ?? 0));
            })
            .ToList();

        return Ok(hasil);
    }

    /// <summary>
    /// Laba kotor per produk — memisahkan barang laris dari barang yang benar-benar
    /// menguntungkan. Berbeda dengan rekap harian, angka di sini sudah bersih dari
    /// retur: pertanyaan yang dijawab adalah "barang mana yang benar-benar
    /// menghasilkan", dan barang yang balik lagi tidak menghasilkan apa-apa.
    /// Nilai yang kembali tetap ditampilkan pada kolomnya sendiri.
    /// </summary>
    [HttpGet("laba-produk")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<List<LabaProdukDto>>> LabaProduk(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, [FromQuery] Guid? produkId,
        [FromQuery] Guid? penggunaId, [FromQuery] int batas = 50, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 30);

        // Nilai produk diambil lewat proyeksi, bukan Include, karena bentuk kueri
        // berubah setelah Join sehingga Include tidak ikut terbawa.
        var data = await _db.PenjualanBaris.AsNoTracking()
            .Where(b => produkId == null || b.ProdukId == produkId)
            .Join(_db.Penjualan.Where(p => p.CabangId == cabangId && p.Status == "Selesai"
                                           && p.Waktu >= mulai && p.Waktu < akhir
                                           && (penggunaId == null || p.KasirId == penggunaId)),
                  b => b.PenjualanId, p => p.Id, (b, p) => b)
            .Join(_db.Produk, b => b.ProdukId, pr => pr.Id, (b, pr) => new
            {
                b.ProdukId, pr.Nama, pr.SatuanDasar, b.QtyDasar, b.Subtotal, b.LabaKotor
            })
            .ToListAsync(ct);

        var returBaris = await _db.ReturPenjualanBaris.AsNoTracking()
            .Where(rb => produkId == null || rb.ProdukId == produkId)
            .Join(_db.ReturPenjualan.Where(r => r.CabangId == cabangId
                                                && r.Waktu >= mulai && r.Waktu < akhir),
                  rb => rb.ReturId, r => r.Id, (rb, r) => new { Baris = rb, Retur = r })
            .Join(_db.Penjualan, x => x.Retur.PenjualanId, p => p.Id, (x, p) => new
            {
                x.Baris.ProdukId, x.Baris.QtyDasar, x.Baris.Subtotal, x.Baris.LabaKoreksi, p.KasirId
            })
            .Where(x => penggunaId == null || x.KasirId == penggunaId)
            .ToListAsync(ct);

        var perProdukRetur = returBaris
            .GroupBy(x => x.ProdukId)
            .ToDictionary(g => g.Key, g => new
            {
                Qty = g.Sum(x => x.QtyDasar),
                Nilai = g.Sum(x => x.Subtotal),
                Laba = g.Sum(x => x.LabaKoreksi)
            });

        var hasil = data
            .GroupBy(b => new { b.ProdukId, b.Nama, b.SatuanDasar })
            .Select(g =>
            {
                var r = perProdukRetur.TryGetValue(g.Key.ProdukId, out var v) ? v : null;
                var qty = g.Sum(x => x.QtyDasar) - (r?.Qty ?? 0);
                var omzet = g.Sum(x => x.Subtotal) - (r?.Nilai ?? 0);
                var laba = g.Sum(x => x.LabaKotor) - (r?.Laba ?? 0);

                return new LabaProdukDto(g.Key.Nama, qty, g.Key.SatuanDasar,
                    omzet, omzet - laba, laba,
                    omzet == 0 ? 0 : Math.Round(laba / omzet * 100, 2, MidpointRounding.AwayFromZero),
                    r?.Qty ?? 0, r?.Nilai ?? 0);
            })
            .OrderByDescending(x => x.LabaKotor)
            .Take(Math.Clamp(batas, 1, 500))
            .ToList();

        return Ok(hasil);
    }

    /// <summary>Barang yang tidak bergerak — modal yang mengendap di rak.</summary>
    [HttpGet("produk-mati")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult> ProdukMati([FromQuery] int hari = 60, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var batasWaktu = DateTime.Today.AddDays(-hari).ToUniversalTime();

        // Nota batal tidak dihitung sebagai pergerakan: barangnya tidak pernah
        // benar-benar keluar, jadi tidak boleh membuat barang mati tampak laku.
        var terjual = await _db.PenjualanBaris.AsNoTracking()
            .Join(_db.Penjualan.Where(p => p.CabangId == cabangId && p.Status == "Selesai"
                                           && p.Waktu >= batasWaktu),
                  b => b.PenjualanId, p => p.Id, (b, p) => b.ProdukId)
            .Distinct().ToListAsync(ct);

        var data = await _db.Stok.AsNoTracking().Include(s => s.Produk)
            .Where(s => s.CabangId == cabangId && s.QtyDasar > 0
                        && s.Produk!.Aktif && !terjual.Contains(s.ProdukId))
            .OrderByDescending(s => s.QtyDasar * s.Produk!.HargaPokokRata)
            .Select(s => new
            {
                s.Produk!.Kode, s.Produk.Nama, s.QtyDasar, s.Produk.SatuanDasar,
                NilaiTertahan = s.QtyDasar * s.Produk.HargaPokokRata
            })
            .Take(100).ToListAsync(ct);

        return Ok(new { hari, data });
    }

    /// <summary>
    /// Komposisi cara bayar — memperlihatkan berapa banyak uang yang belum benar-benar masuk.
    /// Angkanya sebelum retur, sejalan dengan kolom omzet kotor di rekap harian.
    /// </summary>
    [HttpGet("metode-bayar")]
    public async Task<ActionResult<List<MetodeBayarDto>>> MetodeBayar(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, [FromQuery] Guid? penggunaId,
        CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 29);

        var data = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == cabangId && p.Status == "Selesai" && p.Waktu >= mulai && p.Waktu < akhir
                        && (penggunaId == null || p.KasirId == penggunaId))
            .GroupBy(p => p.MetodeBayar)
            .Select(g => new MetodeBayarDto(g.Key, g.Count(), g.Sum(x => x.Total)))
            .ToListAsync(ct);

        // Urutan tetap agar warna satu metode tidak berpindah saat rentang tanggal diubah.
        var urutan = new[] { "Tunai", "QRIS", "Transfer", "Tempo" };
        return Ok(data.OrderBy(x => Array.IndexOf(urutan, x.Metode)).ToList());
    }

    /// <summary>Omzet per kategori — memperlihatkan rak mana yang benar-benar menghidupi toko.</summary>
    [HttpGet("kategori")]
    public async Task<ActionResult<List<OmzetKategoriDto>>> Kategori(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 29);

        var data = await _db.PenjualanBaris.AsNoTracking()
            .Join(_db.Penjualan.Where(p => p.CabangId == cabangId && p.Status == "Selesai"
                                           && p.Waktu >= mulai && p.Waktu < akhir),
                  b => b.PenjualanId, p => p.Id, (b, p) => b)
            .Join(_db.Produk, b => b.ProdukId, pr => pr.Id, (b, pr) => new { b.Subtotal, b.LabaKotor, pr.KategoriId })
            .GroupJoin(_db.Kategori, x => x.KategoriId, k => k.Id, (x, ks) => new { x.Subtotal, x.LabaKotor, ks })
            .SelectMany(x => x.ks.DefaultIfEmpty(), (x, k) => new { x.Subtotal, x.LabaKotor, Kategori = k!.Nama })
            .GroupBy(x => x.Kategori)
            .Select(g => new OmzetKategoriDto(g.Key ?? "Tanpa kategori", g.Sum(x => x.Subtotal), g.Sum(x => x.LabaKotor)))
            .ToListAsync(ct);

        return Ok(data.OrderByDescending(x => x.Omzet).ToList());
    }

    /// <summary>Sebaran transaksi per jam — dasar untuk mengatur giliran kasir.</summary>
    [HttpGet("jam-sibuk")]
    public async Task<ActionResult<List<JamSibukDto>>> JamSibuk(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 29);

        // Jam dihitung di memori karena yang dimaksud adalah jam dinding setempat,
        // bukan jam UTC yang tersimpan di basis data.
        var data = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == cabangId && p.Status == "Selesai" && p.Waktu >= mulai && p.Waktu < akhir)
            .Select(p => new { p.Waktu, p.Total })
            .ToListAsync(ct);

        var perJam = data
            .GroupBy(p => p.Waktu.LocalDateTime.Hour)
            .ToDictionary(g => g.Key, g => new { Jml = g.Count(), Omzet = g.Sum(x => x.Total) });

        // Semua jam tetap muncul supaya sumbu grafik tidak melompat-lompat.
        var hasil = Enumerable.Range(0, 24)
            .Select(j => new JamSibukDto(j,
                perJam.TryGetValue(j, out var v) ? v.Jml : 0,
                perJam.TryGetValue(j, out var w) ? w.Omzet : 0))
            .ToList();

        return Ok(hasil);
    }

    /// <summary>Pelanggan penyumbang omzet terbesar.</summary>
    [HttpGet("pelanggan-teratas")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<List<PelangganTeratasDto>>> PelangganTeratas(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        [FromQuery] int batas = 10, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var (mulai, akhir) = Rentang(dari, sampai, bawaanHari: 29);

        // Pengelompokan dilakukan setelah data diambil: gabungan tabel lalu GroupBy
        // dengan agregat di atasnya tidak bisa diterjemahkan ke SQL oleh EF Core.
        var data = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == cabangId && p.Status == "Selesai"
                        && p.Waktu >= mulai && p.Waktu < akhir && p.PelangganId != null)
            .Join(_db.Pelanggan, p => p.PelangganId, pl => (Guid?)pl.Id,
                  (p, pl) => new { pl.Nama, p.Total, p.LabaKotor })
            .ToListAsync(ct);

        var hasil = data
            .GroupBy(x => x.Nama)
            .Select(g => new PelangganTeratasDto(g.Key, g.Count(), g.Sum(x => x.Total), g.Sum(x => x.LabaKotor)))
            .OrderByDescending(x => x.Omzet)
            .Take(Math.Clamp(batas, 1, 100))
            .ToList();

        return Ok(hasil);
    }

    /// <summary>
    /// Rentang tanggal yang dipakai seluruh laporan. Tanggal diterima sebagai tanggal
    /// setempat lalu diubah ke UTC, karena kolom waktu disimpan sebagai timestamptz
    /// dan Npgsql hanya menerima offset UTC.
    /// </summary>
    private static (DateTime mulai, DateTime akhir) Rentang(
        DateOnly? dari, DateOnly? sampai, int bawaanHari = 0)
    {
        var awal = dari ?? DateOnly.FromDateTime(DateTime.Today.AddDays(-bawaanHari));
        var akhir = (sampai ?? DateOnly.FromDateTime(DateTime.Today)).AddDays(1);
        return (KeUtc(awal), KeUtc(akhir));
    }

    private static DateTime KeUtc(DateOnly tanggal)
        => DateTime.SpecifyKind(tanggal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
}
