using Grosira.Api.Data;
using Grosira.Api.Domain;

namespace Grosira.Tests;

/// <summary>
/// Data master secukupnya untuk uji. Sengaja memakai angka yang mudah dibagi
/// (dus isi 48, krat isi 24) supaya kegagalan uji menunjuk ke logika yang
/// salah, bukan ke pembulatan yang menyulitkan pembacaan.
/// </summary>
public class Benih
{
    public Guid CabangId { get; init; }
    public Guid KasirId { get; init; }
    public Guid PemilikId { get; init; }

    public Produk Air { get; init; } = null!;
    public ProdukSatuan Botol { get; init; } = null!;
    public ProdukSatuan Krat { get; init; } = null!;
    public ProdukSatuan Dus { get; init; } = null!;

    public LevelHarga LevelGrosir { get; init; } = null!;
    public Pelanggan Umum { get; init; } = null!;
    public Pelanggan Grosir { get; init; } = null!;
    public Pemasok Pemasok { get; init; } = null!;

    public static async Task<Benih> TanamAsync(GrosiraDbContext db)
    {
        var cabang = new Cabang { Id = Guid.NewGuid(), Kode = "C1", Nama = "Toko Uji", Aktif = true };
        var kasir = new Pengguna
        {
            Id = Guid.NewGuid(), CabangId = cabang.Id, Nama = "Kasir Uji",
            Username = "kasir.uji", PasswordHash = "x", Peran = "Kasir", Aktif = true
        };
        var pemilik = new Pengguna
        {
            Id = Guid.NewGuid(), CabangId = cabang.Id, Nama = "Pemilik Uji",
            Username = "pemilik.uji", PasswordHash = "x", Peran = "Pemilik", Aktif = true
        };

        var level = new LevelHarga { Id = Guid.NewGuid(), Nama = "Grosir", Urutan = 1 };

        var air = new Produk
        {
            Id = Guid.NewGuid(), Kode = "AIR", Nama = "Air mineral 600 ml",
            SatuanDasar = "botol",
            HargaJualDasar = 3000m,
            HargaMinimum = 2500m,
            HargaPokokRata = 0m,
            TitikPesanUlang = 100m,
            Aktif = true
        };
        var botol = new ProdukSatuan { Id = Guid.NewGuid(), ProdukId = air.Id, Nama = "botol", Faktor = 1m, Urutan = 1 };
        var krat = new ProdukSatuan { Id = Guid.NewGuid(), ProdukId = air.Id, Nama = "krat", Faktor = 24m, Urutan = 2 };
        var dus = new ProdukSatuan { Id = Guid.NewGuid(), ProdukId = air.Id, Nama = "dus", Faktor = 48m, Urutan = 3 };

        var umum = new Pelanggan
        {
            Id = Guid.NewGuid(), Kode = "P1", Nama = "Warung Umum",
            LimitKredit = 0m, TempoHari = 7, Aktif = true
        };
        var grosir = new Pelanggan
        {
            Id = Guid.NewGuid(), Kode = "P2", Nama = "Agen Grosir",
            LevelHargaId = level.Id, LimitKredit = 500_000m, TempoHari = 14, Aktif = true
        };

        var pemasok = new Pemasok
        {
            Id = Guid.NewGuid(), Kode = "S1", Nama = "PT Sumber Air",
            TempoHari = 14, Aktif = true
        };

        db.Cabang.Add(cabang);
        db.Pengguna.AddRange(kasir, pemilik);
        db.LevelHarga.Add(level);
        db.Produk.Add(air);
        db.ProdukSatuan.AddRange(botol, krat, dus);
        db.Pelanggan.AddRange(umum, grosir);
        db.Pemasok.Add(pemasok);
        await db.SaveChangesAsync();

        return new Benih
        {
            CabangId = cabang.Id, KasirId = kasir.Id, PemilikId = pemilik.Id,
            Air = air, Botol = botol, Krat = krat, Dus = dus,
            LevelGrosir = level, Umum = umum, Grosir = grosir, Pemasok = pemasok
        };
    }

    /// <summary>Menaruh stok awal beserta harga pokoknya, lewat jalur resmi kartu stok.</summary>
    public async Task IsiStokAsync(Grosira.Api.Services.LayananStok stok, GrosiraDbContext db,
        decimal qtyDasar, decimal hargaPokokDasar)
    {
        await stok.MasukAsync(CabangId, Air.Id, qtyDasar, hargaPokokDasar,
            "Pembelian", null, "AWAL", "Stok awal uji");
        await db.SaveChangesAsync();
    }

    public AturanHarga Aturan(decimal hargaDasar, Guid? satuanId = null, decimal qtyMinDasar = 0,
        Guid? levelId = null, Guid? pelangganId = null, bool aktif = true,
        DateOnly? mulai = null, DateOnly? sampai = null) => new()
    {
        Id = Guid.NewGuid(),
        ProdukId = Air.Id,
        SatuanId = satuanId,
        LevelHargaId = levelId,
        PelangganId = pelangganId,
        QtyMinDasar = qtyMinDasar,
        HargaDasar = hargaDasar,
        BerlakuMulai = mulai,
        BerlakuSampai = sampai,
        Aktif = aktif
    };
}
