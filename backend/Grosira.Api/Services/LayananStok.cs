using Grosira.Api.Data;
using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Satu-satunya pintu masuk perubahan stok. Setiap perubahan saldo
/// selalu menulis satu baris kartu stok, sehingga saldo dapat ditelusuri.
/// Harga pokok memakai metode rata-rata bergerak (moving average).
/// </summary>
public class LayananStok
{
    private readonly GrosiraDbContext _db;
    public LayananStok(GrosiraDbContext db) => _db = db;

    public async Task<decimal> SaldoAsync(Guid cabangId, Guid produkId, CancellationToken ct = default)
        => await _db.Stok.Where(s => s.CabangId == cabangId && s.ProdukId == produkId)
                         .Select(s => s.QtyDasar).FirstOrDefaultAsync(ct);

    /// <summary>Barang masuk. Memperbarui harga pokok rata-rata produk.</summary>
    public async Task MasukAsync(Guid cabangId, Guid produkId, decimal qtyDasar, decimal hargaPokokDasar,
        string jenis, Guid? referensiId, string? referensiNomor, string? catatan = null,
        CancellationToken ct = default)
    {
        if (qtyDasar <= 0) throw new ArgumentException("Kuantitas masuk harus lebih besar dari nol.");

        var stok = await AmbilAtauBuatStokAsync(cabangId, produkId, ct);
        var produk = await _db.Produk.FirstAsync(p => p.Id == produkId, ct);

        // rata-rata bergerak: (nilai lama + nilai masuk) / (qty lama + qty masuk)
        var qtyLama = stok.QtyDasar;
        if (qtyLama + qtyDasar > 0)
        {
            var nilaiLama = qtyLama * produk.HargaPokokRata;
            var nilaiMasuk = qtyDasar * hargaPokokDasar;
            produk.HargaPokokRata = Math.Round((nilaiLama + nilaiMasuk) / (qtyLama + qtyDasar), 4,
                MidpointRounding.AwayFromZero);
        }

        stok.QtyDasar += qtyDasar;
        stok.DiperbaruiPada = DateTimeOffset.UtcNow;

        _db.KartuStok.Add(new KartuStok
        {
            CabangId = cabangId, ProdukId = produkId, Waktu = DateTimeOffset.UtcNow,
            Jenis = jenis, ReferensiId = referensiId, ReferensiNomor = referensiNomor,
            QtyMasuk = qtyDasar, QtyKeluar = 0, SaldoDasar = stok.QtyDasar,
            HppDasar = produk.HargaPokokRata, Catatan = catatan
        });
    }

    /// <summary>Barang keluar. Mengembalikan harga pokok yang dipakai untuk baris ini.</summary>
    public async Task<decimal> KeluarAsync(Guid cabangId, Guid produkId, decimal qtyDasar,
        string jenis, Guid? referensiId, string? referensiNomor, bool izinkanMinus = false,
        string? catatan = null, CancellationToken ct = default)
    {
        if (qtyDasar <= 0) throw new ArgumentException("Kuantitas keluar harus lebih besar dari nol.");

        var stok = await AmbilAtauBuatStokAsync(cabangId, produkId, ct);
        var produk = await _db.Produk.FirstAsync(p => p.Id == produkId, ct);

        if (!izinkanMinus && stok.QtyDasar < qtyDasar)
            throw new InvalidOperationException(
                $"Stok {produk.Nama} tinggal {stok.QtyDasar:0.###} {produk.SatuanDasar}, " +
                $"tidak cukup untuk {qtyDasar:0.###} {produk.SatuanDasar}.");

        stok.QtyDasar -= qtyDasar;
        stok.DiperbaruiPada = DateTimeOffset.UtcNow;

        _db.KartuStok.Add(new KartuStok
        {
            CabangId = cabangId, ProdukId = produkId, Waktu = DateTimeOffset.UtcNow,
            Jenis = jenis, ReferensiId = referensiId, ReferensiNomor = referensiNomor,
            QtyMasuk = 0, QtyKeluar = qtyDasar, SaldoDasar = stok.QtyDasar,
            HppDasar = produk.HargaPokokRata, Catatan = catatan
        });

        return produk.HargaPokokRata;
    }

    /// <summary>Penyesuaian hasil opname: menyamakan saldo sistem dengan hitungan fisik.</summary>
    public async Task<decimal> SesuaikanAsync(Guid cabangId, Guid produkId, decimal qtyFisik,
        Guid? referensiId, string? referensiNomor, CancellationToken ct = default)
    {
        var stok = await AmbilAtauBuatStokAsync(cabangId, produkId, ct);
        var produk = await _db.Produk.FirstAsync(p => p.Id == produkId, ct);
        var selisih = qtyFisik - stok.QtyDasar;
        if (selisih == 0) return 0;

        stok.QtyDasar = qtyFisik;
        stok.DiperbaruiPada = DateTimeOffset.UtcNow;

        _db.KartuStok.Add(new KartuStok
        {
            CabangId = cabangId, ProdukId = produkId, Waktu = DateTimeOffset.UtcNow,
            Jenis = "Opname", ReferensiId = referensiId, ReferensiNomor = referensiNomor,
            QtyMasuk = selisih > 0 ? selisih : 0,
            QtyKeluar = selisih < 0 ? -selisih : 0,
            SaldoDasar = qtyFisik, HppDasar = produk.HargaPokokRata,
            Catatan = "Penyesuaian hasil opname"
        });

        return selisih;
    }

    private async Task<Stok> AmbilAtauBuatStokAsync(Guid cabangId, Guid produkId, CancellationToken ct)
    {
        var stok = await _db.Stok.FirstOrDefaultAsync(s => s.CabangId == cabangId && s.ProdukId == produkId, ct);
        if (stok is null)
        {
            stok = new Stok { CabangId = cabangId, ProdukId = produkId, QtyDasar = 0 };
            _db.Stok.Add(stok);
        }
        return stok;
    }
}
