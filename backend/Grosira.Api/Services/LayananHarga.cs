using Grosira.Api.Data;
using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

public record HasilHarga(
    decimal HargaDasar,      // harga per satuan dasar
    decimal HargaSatuan,     // harga per satuan yang dipakai kasir
    string Sumber,           // Khusus | Level | Umum | Dasar
    bool KenaHargaMinimum);

/// <summary>
/// Menentukan harga jual untuk satu baris transaksi.
///
/// Urutan keutamaan aturan (dari paling spesifik):
///   1. Harga khusus pelanggan tertentu
///   2. Harga level pelanggan (Eceran/Grosir/Agen)
///   3. Harga umum semua level
///   4. Harga jual dasar pada master produk
/// Di setiap tingkat, dipilih rentang kuantitas terbesar yang terpenuhi.
/// Harga tidak pernah turun di bawah harga minimum produk.
/// </summary>
public class LayananHarga
{
    private readonly GrosiraDbContext _db;
    public LayananHarga(GrosiraDbContext db) => _db = db;

    public async Task<HasilHarga> HitungAsync(
        Guid produkId, decimal qtyDasar, Guid? pelangganId, decimal faktorSatuan,
        CancellationToken ct = default)
    {
        var produk = await _db.Produk.AsNoTracking().FirstOrDefaultAsync(p => p.Id == produkId, ct)
                     ?? throw new InvalidOperationException("Produk tidak ditemukan.");

        Guid? levelId = null;
        if (pelangganId is not null)
        {
            levelId = await _db.Pelanggan.AsNoTracking()
                .Where(p => p.Id == pelangganId)
                .Select(p => p.LevelHargaId)
                .FirstOrDefaultAsync(ct);
        }

        var hariIni = DateOnly.FromDateTime(DateTime.UtcNow);

        var kandidat = await _db.AturanHarga.AsNoTracking()
            .Where(a => a.ProdukId == produkId
                        && a.Aktif
                        && a.QtyMinDasar <= qtyDasar
                        && (a.BerlakuMulai == null || a.BerlakuMulai <= hariIni)
                        && (a.BerlakuSampai == null || a.BerlakuSampai >= hariIni))
            .ToListAsync(ct);

        decimal hargaDasar = produk.HargaJualDasar;
        string sumber = "Dasar";

        var khusus = kandidat
            .Where(a => pelangganId != null && a.PelangganId == pelangganId)
            .OrderByDescending(a => a.QtyMinDasar).FirstOrDefault();

        var perLevel = kandidat
            .Where(a => a.PelangganId == null && levelId != null && a.LevelHargaId == levelId)
            .OrderByDescending(a => a.QtyMinDasar).FirstOrDefault();

        var umum = kandidat
            .Where(a => a.PelangganId == null && a.LevelHargaId == null)
            .OrderByDescending(a => a.QtyMinDasar).FirstOrDefault();

        if (khusus is not null)      { hargaDasar = khusus.HargaDasar;  sumber = "Khusus"; }
        else if (perLevel is not null) { hargaDasar = perLevel.HargaDasar; sumber = "Level"; }
        else if (umum is not null)     { hargaDasar = umum.HargaDasar;     sumber = "Umum"; }

        bool kenaMinimum = false;
        if (produk.HargaMinimum > 0 && hargaDasar < produk.HargaMinimum)
        {
            hargaDasar = produk.HargaMinimum;
            kenaMinimum = true;
        }

        var hargaSatuan = Math.Round(hargaDasar * faktorSatuan, 2, MidpointRounding.AwayFromZero);
        return new HasilHarga(hargaDasar, hargaSatuan, sumber, kenaMinimum);
    }

    /// <summary>Memeriksa apakah harga manual kasir masih di atas harga minimum.</summary>
    public async Task<bool> HargaManualDiizinkanAsync(Guid produkId, decimal hargaDasarDiminta, CancellationToken ct = default)
    {
        var minimum = await _db.Produk.AsNoTracking()
            .Where(p => p.Id == produkId).Select(p => p.HargaMinimum).FirstOrDefaultAsync(ct);
        return minimum <= 0 || hargaDasarDiminta >= minimum;
    }
}
