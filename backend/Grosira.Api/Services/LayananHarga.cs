using Grosira.Api.Data;
using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

public record HasilHarga(
    decimal HargaDasar,      // harga per satuan dasar
    decimal HargaSatuan,     // harga per satuan yang dipakai kasir
    string Sumber,           // Khusus | Level | Umum | Dasar (+ " per <satuan>" bila terikat satuan)
    bool KenaHargaMinimum);

/// <summary>
/// Menentukan harga jual untuk satu baris transaksi.
///
/// Aturan dipilih menurut dua sumbu kekhususan sekaligus:
///
///   siapa yang membeli          apa satuannya
///   ------------------          -------------
///   1. pelanggan tertentu       a. satuan itu persis (mis. hanya berlaku untuk "dus")
///   2. level pelanggan          b. satuan apa pun
///   3. semua pelanggan
///
/// Urutannya: 1a, 1b, 2a, 2b, 3a, 3b, lalu harga jual dasar produk. Sumbu
/// "siapa" selalu menang lebih dulu — harga khusus seorang pelanggan untuk
/// satuan apa pun tetap mengalahkan harga dus yang berlaku umum, karena
/// kesepakatan dengan orang tertentu memang dibuat untuk menimpa daftar harga.
///
/// Di setiap tingkat diambil rentang kuantitas terbesar yang terpenuhi.
/// Harga tidak pernah turun di bawah harga minimum produk.
///
/// Sumbu satuan ada karena "beli banyak" dan "beli per dus" bukan hal yang
/// sama di toko grosir: 24 pcs eceran dilayani satu per satu dari rak,
/// sedangkan 1 dus diangkat sekali dari gudang. Sebelumnya perbedaan itu
/// hanya bisa didekati lewat ambang kuantitas, yang menyamakan keduanya.
/// </summary>
public class LayananHarga
{
    private readonly GrosiraDbContext _db;
    public LayananHarga(GrosiraDbContext db) => _db = db;

    public async Task<HasilHarga> HitungAsync(
        Guid produkId, decimal qtyDasar, Guid? pelangganId, decimal faktorSatuan,
        Guid? satuanId = null, CancellationToken ct = default)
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
                        && (a.SatuanId == null || a.SatuanId == satuanId)
                        && (a.BerlakuMulai == null || a.BerlakuMulai <= hariIni)
                        && (a.BerlakuSampai == null || a.BerlakuSampai >= hariIni))
            .ToListAsync(ct);

        decimal hargaDasar = produk.HargaJualDasar;
        string sumber = "Dasar";

        // Diperiksa berurutan; yang pertama ketemu langsung dipakai.
        var jenjang = new (Func<AturanHarga, bool> Cocok, string Nama)[]
        {
            (a => pelangganId != null && a.PelangganId == pelangganId && a.SatuanId != null, "Khusus"),
            (a => pelangganId != null && a.PelangganId == pelangganId && a.SatuanId == null, "Khusus"),
            (a => a.PelangganId == null && levelId != null && a.LevelHargaId == levelId && a.SatuanId != null, "Level"),
            (a => a.PelangganId == null && levelId != null && a.LevelHargaId == levelId && a.SatuanId == null, "Level"),
            (a => a.PelangganId == null && a.LevelHargaId == null && a.SatuanId != null, "Umum"),
            (a => a.PelangganId == null && a.LevelHargaId == null && a.SatuanId == null, "Umum")
        };

        foreach (var (cocok, nama) in jenjang)
        {
            var pilih = kandidat.Where(cocok)
                .OrderByDescending(a => a.QtyMinDasar)
                .FirstOrDefault();

            if (pilih is null) continue;

            hargaDasar = pilih.HargaDasar;
            // Ditandai supaya kasir tahu harga ini muncul karena satuannya,
            // bukan karena kebetulan jumlahnya banyak.
            sumber = pilih.SatuanId != null ? $"{nama} per satuan" : nama;
            break;
        }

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
