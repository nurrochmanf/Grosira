using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Surat jalan: bukti barang berpindah tangan ke pelanggan.
///
/// Nota membuktikan barang dijual, surat jalan membuktikan barang sampai.
/// Keduanya berbeda dan sering berjarak beberapa hari — barang diambil
/// besok, diantar lusa, diterima orang yang bukan pemilik toko. Tanpa
/// dokumen ini, keluhan "barang saya kurang satu dus" tidak punya kertas
/// bertanda tangan yang bisa ditengok kembali.
///
/// Pengiriman TIDAK menyentuh stok. Barang sudah keluar dari saldo saat
/// nota dibuat di kasir; mencatatnya lagi di sini akan membuat satu barang
/// terhitung keluar dua kali. Yang dicatat hanyalah perpindahan tangan.
/// </summary>
public class LayananPengiriman
{
    private readonly GrosiraDbContext _db;
    private readonly LayananPenomoran _nomor;

    public LayananPengiriman(GrosiraDbContext db, LayananPenomoran nomor)
        => (_db, _nomor) = (db, nomor);

    /// <summary>
    /// Isi nota beserta sisa yang belum pernah dibuatkan surat jalan, supaya
    /// satu nota bisa diantar bertahap tanpa pernah melebihi isinya.
    /// </summary>
    public async Task<SumberPengirimanDto> SumberAsync(Guid penjualanId, Guid cabangId,
        CancellationToken ct = default)
    {
        var penjualan = await _db.Penjualan.AsNoTracking()
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pelanggan)
            .FirstOrDefaultAsync(p => p.Id == penjualanId && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Nota tidak ditemukan di cabang ini.");

        if (penjualan.Status == "Batal")
            throw new InvalidOperationException(
                $"Nota {penjualan.Nomor} sudah dibatalkan, jadi tidak ada barang yang perlu diantar.");

        var sudah = await SudahDikirimAsync(penjualan.Id, ct);

        var baris = penjualan.Baris.Select(b =>
        {
            var terkirim = sudah.TryGetValue(b.Id, out var q) ? q : 0;
            return new BarisSumberKirimDto(b.Id, b.ProdukId, b.Produk?.Nama ?? "-", b.SatuanNama,
                b.Faktor, b.Qty, terkirim, Math.Max(0, b.Qty - terkirim));
        }).ToList();

        return new SumberPengirimanDto(penjualan.Id, penjualan.Nomor, penjualan.Waktu,
            penjualan.Pelanggan?.Nama, penjualan.Pelanggan?.Alamat, penjualan.Total, baris);
    }

    public async Task<Pengiriman> BuatAsync(BuatPengirimanRequest req, Guid cabangId, Guid olehId,
        CancellationToken ct = default)
    {
        var diminta = (req.Baris ?? new List<BarisReturRequest>())
            .Where(b => b.Qty > 0)
            .GroupBy(b => b.BarisId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        if (diminta.Count == 0)
            throw new InvalidOperationException(
                "Tidak ada barang yang dipilih untuk diantar. Isi kuantitas minimal satu baris.");

        var penjualan = await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pelanggan)
            .FirstOrDefaultAsync(p => p.Id == req.PenjualanId && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Nota tidak ditemukan di cabang ini.");

        if (penjualan.Status == "Batal")
            throw new InvalidOperationException(
                $"Nota {penjualan.Nomor} sudah dibatalkan, jadi tidak bisa dibuatkan surat jalan.");

        var sudah = await SudahDikirimAsync(penjualan.Id, ct);

        var pengiriman = new Pengiriman
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("SJ", ct),
            CabangId = cabangId,
            PenjualanId = penjualan.Id,
            Tanggal = req.Tanggal ?? DateOnly.FromDateTime(DateTime.Today),
            Status = "Disiapkan",
            // Alamat disalin, bukan dirujuk: pelanggan boleh pindah alamat
            // besok, tapi surat jalan ini harus tetap menunjukkan ke mana
            // barangnya benar-benar diantar hari itu.
            AlamatKirim = string.IsNullOrWhiteSpace(req.AlamatKirim)
                ? penjualan.Pelanggan?.Alamat
                : req.AlamatKirim.Trim(),
            Sopir = req.Sopir,
            Kendaraan = req.Kendaraan,
            Catatan = req.Catatan,
            DibuatOleh = olehId,
            DibuatPada = DateTimeOffset.UtcNow
        };

        foreach (var (barisId, qty) in diminta)
        {
            var asal = penjualan.Baris.FirstOrDefault(b => b.Id == barisId)
                ?? throw new InvalidOperationException("Baris yang dikirim bukan bagian dari nota ini.");

            var sisa = asal.Qty - (sudah.TryGetValue(asal.Id, out var s) ? s : 0);
            if (qty > sisa)
                throw new InvalidOperationException(
                    $"{asal.Produk?.Nama} hanya menyisakan {sisa:0.###} {asal.SatuanNama} yang belum diantar; " +
                    "sisanya sudah masuk surat jalan lain.");

            pengiriman.Baris.Add(new PengirimanBaris
            {
                Id = Guid.NewGuid(),
                PengirimanId = pengiriman.Id,
                PenjualanBarisId = asal.Id,
                ProdukId = asal.ProdukId,
                SatuanNama = asal.SatuanNama,
                Faktor = asal.Faktor,
                Qty = qty,
                QtyDasar = qty * asal.Faktor
            });
        }

        _db.Pengiriman.Add(pengiriman);
        await _db.SaveChangesAsync(ct);

        return await AmbilAsync(pengiriman.Id, cabangId, ct);
    }

    /// <summary>
    /// Menggerakkan surat jalan: Disiapkan -> Dikirim -> Diterima.
    ///
    /// Urutannya dijaga satu arah karena tiap langkah menuliskan waktu yang
    /// tidak boleh dikarang: "Diterima" berarti ada orang yang benar-benar
    /// menerimanya, jadi namanya wajib diisi. Tanpa nama, statusnya hanya
    /// pernyataan sepihak dari orang yang mengetiknya di kantor.
    /// </summary>
    public async Task<Pengiriman> UbahStatusAsync(Guid id, UbahStatusPengirimanRequest req,
        Guid cabangId, CancellationToken ct = default)
    {
        var pengiriman = await _db.Pengiriman.Include(p => p.Baris)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Surat jalan tidak ditemukan di cabang ini.");

        if (pengiriman.Status == "Batal")
            throw new InvalidOperationException(
                $"Surat jalan {pengiriman.Nomor} sudah dibatalkan.");

        var lanjutan = new Dictionary<string, string>
        {
            ["Disiapkan"] = "Dikirim",
            ["Dikirim"] = "Diterima"
        };

        if (!lanjutan.TryGetValue(pengiriman.Status, out var berikutnya))
            throw new InvalidOperationException(
                $"Surat jalan {pengiriman.Nomor} sudah berstatus {pengiriman.Status}.");

        if (req.Status != berikutnya)
            throw new InvalidOperationException(
                $"Dari {pengiriman.Status}, langkah berikutnya adalah {berikutnya}.");

        if (berikutnya == "Dikirim")
        {
            pengiriman.DikirimPada = DateTimeOffset.UtcNow;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(req.Penerima))
                throw new InvalidOperationException(
                    "Nama penerima wajib diisi. Itulah satu-satunya isi surat jalan yang " +
                    "membuktikan barang benar-benar sampai ke tangan orang.");

            pengiriman.Penerima = req.Penerima.Trim();
            pengiriman.DiterimaPada = DateTimeOffset.UtcNow;
        }

        pengiriman.Status = berikutnya;
        if (!string.IsNullOrWhiteSpace(req.Catatan)) pengiriman.Catatan = req.Catatan;

        await _db.SaveChangesAsync(ct);
        return await AmbilAsync(pengiriman.Id, cabangId, ct);
    }

    /// <summary>
    /// Membatalkan surat jalan yang tidak jadi berangkat. Kuantitasnya kembali
    /// tersedia untuk surat jalan lain. Yang sudah diterima tidak bisa
    /// dibatalkan — barangnya sudah di tangan pelanggan, dan koreksinya
    /// adalah retur, bukan menghapus bukti penerimaan.
    /// </summary>
    public async Task<Pengiriman> BatalkanAsync(Guid id, Guid cabangId, Guid olehId, string alasan,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(alasan))
            throw new InvalidOperationException("Alasan pembatalan surat jalan wajib diisi.");

        var pengiriman = await _db.Pengiriman
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Surat jalan tidak ditemukan di cabang ini.");

        if (pengiriman.Status == "Batal")
            throw new InvalidOperationException($"Surat jalan {pengiriman.Nomor} sudah dibatalkan.");

        if (pengiriman.Status == "Diterima")
            throw new InvalidOperationException(
                $"Surat jalan {pengiriman.Nomor} sudah diterima {pengiriman.Penerima}, " +
                "jadi tidak bisa dibatalkan. Barang yang sudah sampai dikoreksi lewat retur penjualan.");

        pengiriman.Status = "Batal";
        pengiriman.AlasanBatal = alasan.Trim();
        pengiriman.DibatalkanOleh = olehId;
        pengiriman.DibatalkanPada = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await AmbilAsync(pengiriman.Id, cabangId, ct);
    }

    public async Task<Pengiriman> AmbilAsync(Guid id, Guid cabangId, CancellationToken ct = default)
        => await _db.Pengiriman.AsNoTracking()
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Penjualan).ThenInclude(n => n!.Pelanggan)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
           ?? throw new InvalidOperationException("Surat jalan tidak ditemukan di cabang ini.");

    /// <summary>
    /// Berapa yang sudah masuk surat jalan per baris nota. Surat jalan yang
    /// dibatalkan tidak dihitung, sehingga kuantitasnya kembali bisa dipakai.
    /// </summary>
    public async Task<Dictionary<Guid, decimal>> SudahDikirimAsync(Guid penjualanId,
        CancellationToken ct = default)
        => await _db.PengirimanBaris.AsNoTracking()
            .Where(pb => _db.Pengiriman.Any(p => p.Id == pb.PengirimanId
                                                 && p.PenjualanId == penjualanId
                                                 && p.Status != "Batal"))
            .GroupBy(pb => pb.PenjualanBarisId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

    public static PengirimanDto KeDto(Pengiriman p, string cabang) => new(
        p.Id, p.Nomor, p.PenjualanId, p.Penjualan?.Nomor ?? "-", p.Tanggal, p.Status,
        p.Penjualan?.Pelanggan?.Nama, p.Penjualan?.Pelanggan?.Telepon, p.AlamatKirim,
        p.Sopir, p.Kendaraan, p.Catatan, p.Penerima, p.DikirimPada, p.DiterimaPada,
        p.AlasanBatal, cabang,
        p.Baris.Select(b => new BarisPengirimanDto(
            b.Produk?.Nama ?? "-", b.SatuanNama, b.Qty)).ToList());
}
