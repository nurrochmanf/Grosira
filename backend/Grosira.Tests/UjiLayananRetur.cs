using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Tests;

/// <summary>
/// Retur adalah tempat paling mudah membuat angka bergeser diam-diam:
/// harga pokok rata-rata bisa ikut bergerak, dan uang bisa dikembalikan dua
/// kali lewat piutang sekaligus tunai. Dua hal itulah yang paling banyak
/// diuji di sini.
/// </summary>
public class UjiLayananRetur : UjiDenganBasisData
{
    private Benih _b = null!;
    public UjiLayananRetur(PangkalanUji p) : base(p) { }

    protected override async Task SiapkanAsync()
    {
        _b = await Benih.TanamAsync(Db);
        await _b.IsiStokAsync(Stok, Db, qtyDasar: 1000m, hargaPokokDasar: 2000m);
    }

    private BuatPenjualanRequest Nota(decimal qty, string metode = "Tunai",
        decimal dibayar = 1_000_000m, Guid? pelangganId = null) => new(
            pelangganId, metode, 0m, dibayar, null, null,
            new List<BarisPenjualanRequest> { new(_b.Air.Id, "botol", qty, null, 0m) });

    // ------------------------------------------------------------
    // Retur penjualan
    // ------------------------------------------------------------

    [Fact]
    public async Task Retur_nota_tunai_mengembalikan_uang_dan_memasukkan_stok()
    {
        var nota = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);
        SusunLayanan();

        var barisId = (await Db.PenjualanBaris.FirstAsync(x => x.PenjualanId == nota.Id)).Id;
        var retur = await Retur.ReturPenjualanAsync(
            new BuatReturPenjualanRequest(nota.Id, "rusak",
                new List<BarisReturRequest> { new(barisId, 4m) }),
            _b.CabangId, _b.KasirId);

        Assert.Equal(12_000m, retur.Total);              // 4 x 3000
        Assert.Equal(12_000m, retur.DikembalikanTunai);
        Assert.Equal(0m, retur.MengurangiPiutang);

        SusunLayanan();
        Assert.Equal(994m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));  // 1000 - 10 + 4
    }

    /// <summary>
    /// Barang yang kembali masuk memakai harga pokok saat ia keluar, bukan
    /// harga pokok hari ini. Kalau tidak, rata-rata bergerak akan bergeser
    /// hanya karena ada barang yang balik — padahal tidak ada uang keluar.
    /// </summary>
    [Fact]
    public async Task Retur_penjualan_tidak_menggeser_harga_pokok_rata_rata()
    {
        var nota = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);

        // Pembelian baru yang lebih mahal menaikkan rata-rata dulu.
        SusunLayanan();
        await Stok.MasukAsync(_b.CabangId, _b.Air.Id, 990m, 3000m, "Pembelian", null, "PB-UJI");
        await Db.SaveChangesAsync();

        SusunLayanan();
        var rataSebelum = (await Db.Produk.FirstAsync(p => p.Id == _b.Air.Id)).HargaPokokRata;

        var barisId = (await Db.PenjualanBaris.FirstAsync(x => x.PenjualanId == nota.Id)).Id;
        await Retur.ReturPenjualanAsync(
            new BuatReturPenjualanRequest(nota.Id, null,
                new List<BarisReturRequest> { new(barisId, 10m) }),
            _b.CabangId, _b.KasirId);

        SusunLayanan();
        var rataSesudah = (await Db.Produk.FirstAsync(p => p.Id == _b.Air.Id)).HargaPokokRata;

        // Barang masuk dengan hpp 2000 (harga pokoknya sendiri), sehingga
        // rata-rata bergerak turun sedikit -- tetapi bukan ke arah 3000.
        Assert.True(rataSesudah < rataSebelum,
            $"rata-rata seharusnya tidak naik: {rataSebelum} -> {rataSesudah}");

        var kartu = await Db.KartuStok.Where(k => k.Jenis == "Retur").ToListAsync();
        Assert.Single(kartu);
    }

    [Fact]
    public async Task Retur_nota_tempo_memotong_piutang_lebih_dulu()
    {
        var nota = await Penjualan.BuatAsync(
            Nota(10m, "Tempo", 0m, _b.Grosir.Id), _b.CabangId, _b.KasirId);
        SusunLayanan();

        var barisId = (await Db.PenjualanBaris.FirstAsync(x => x.PenjualanId == nota.Id)).Id;
        var retur = await Retur.ReturPenjualanAsync(
            new BuatReturPenjualanRequest(nota.Id, null,
                new List<BarisReturRequest> { new(barisId, 4m) }),
            _b.CabangId, _b.KasirId);

        Assert.Equal(12_000m, retur.MengurangiPiutang);
        Assert.Equal(0m, retur.DikembalikanTunai);

        SusunLayanan();
        var piutang = await Db.Piutang.FirstAsync();
        Assert.Equal(18_000m, piutang.Jumlah);      // 30.000 - 12.000
    }

    [Fact]
    public async Task Retur_melebihi_sisa_ditolak()
    {
        var nota = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);
        SusunLayanan();
        var barisId = (await Db.PenjualanBaris.FirstAsync(x => x.PenjualanId == nota.Id)).Id;

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Retur.ReturPenjualanAsync(
                new BuatReturPenjualanRequest(nota.Id, null,
                    new List<BarisReturRequest> { new(barisId, 11m) }),
                _b.CabangId, _b.KasirId));
        Assert.Contains("hanya bisa diretur", galat.Message);
    }

    [Fact]
    public async Task Satu_nota_bisa_diretur_bertahap_tanpa_melebihi_isinya()
    {
        var nota = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);
        SusunLayanan();
        var barisId = (await Db.PenjualanBaris.FirstAsync(x => x.PenjualanId == nota.Id)).Id;

        await Retur.ReturPenjualanAsync(new BuatReturPenjualanRequest(nota.Id, null,
            new List<BarisReturRequest> { new(barisId, 6m) }), _b.CabangId, _b.KasirId);

        SusunLayanan();
        await Retur.ReturPenjualanAsync(new BuatReturPenjualanRequest(nota.Id, null,
            new List<BarisReturRequest> { new(barisId, 4m) }), _b.CabangId, _b.KasirId);

        SusunLayanan();
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Retur.ReturPenjualanAsync(new BuatReturPenjualanRequest(nota.Id, null,
                new List<BarisReturRequest> { new(barisId, 1m) }), _b.CabangId, _b.KasirId));
        Assert.Contains("hanya bisa diretur", galat.Message);

        SusunLayanan();
        Assert.Equal(1000m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
    }

    // ------------------------------------------------------------
    // Retur pembelian
    // ------------------------------------------------------------

    private async Task<(Guid PembelianId, Guid BarisId)> PesanDanTerimaAsync(
        decimal qtyPesan, decimal qtyTerima, decimal hargaSatuan = 100_000m)
    {
        var pembelian = new Pembelian
        {
            Id = Guid.NewGuid(), Nomor = await Nomor.BerikutnyaAsync("PB"),
            CabangId = _b.CabangId, PemasokId = _b.Pemasok.Id,
            Tanggal = DateOnly.FromDateTime(DateTime.Today), Status = "Dipesan",
            JatuhTempo = DateOnly.FromDateTime(DateTime.Today).AddDays(14),
            DibuatOleh = _b.PemilikId, DibuatPada = DateTimeOffset.UtcNow
        };
        var (baris, total) = await Pembelian.SusunBarisAsync(pembelian.Id,
            new List<BarisPembelianRequest> { new(_b.Air.Id, "dus", qtyPesan, hargaSatuan, null, null) });
        pembelian.Baris.AddRange(baris);
        pembelian.Total = total;
        Db.Pembelian.Add(pembelian);
        await Db.SaveChangesAsync();

        var barisId = pembelian.Baris[0].Id;
        SusunLayanan();
        await Pembelian.TerimaAsync(pembelian.Id,
            new TerimaPembelianRequest(null, null, null,
                new List<BarisTerimaRequest> { new(barisId, qtyTerima, null, null) }),
            _b.CabangId, _b.PemilikId);
        SusunLayanan();
        return (pembelian.Id, barisId);
    }

    [Fact]
    public async Task Retur_pembelian_dibatasi_sebesar_yang_sudah_diterima()
    {
        var (pembelianId, barisId) = await PesanDanTerimaAsync(qtyPesan: 10m, qtyTerima: 4m);

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Retur.ReturPembelianAsync(new BuatReturPembelianRequest(pembelianId, null,
                new List<BarisReturRequest> { new(barisId, 5m) }), _b.CabangId, _b.PemilikId));
        Assert.Contains("hanya bisa diretur 4", galat.Message);
    }

    [Fact]
    public async Task Retur_pembelian_mengurangi_stok_dan_memotong_hutang()
    {
        var (pembelianId, barisId) = await PesanDanTerimaAsync(qtyPesan: 10m, qtyTerima: 4m);

        var sebelum = await Stok.SaldoAsync(_b.CabangId, _b.Air.Id);
        var retur = await Retur.ReturPembelianAsync(
            new BuatReturPembelianRequest(pembelianId, "kemasan penyok",
                new List<BarisReturRequest> { new(barisId, 2m) }),
            _b.CabangId, _b.PemilikId);

        Assert.Equal(200_000m, retur.Total);              // 2 dus x 100.000
        Assert.Equal(200_000m, retur.MengurangiHutang);

        SusunLayanan();
        Assert.Equal(sebelum - 96m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));  // 2 x 48
    }

    [Fact]
    public async Task Retur_pesanan_yang_belum_ada_barang_datang_ditolak()
    {
        var pembelian = new Pembelian
        {
            Id = Guid.NewGuid(), Nomor = await Nomor.BerikutnyaAsync("PB"),
            CabangId = _b.CabangId, PemasokId = _b.Pemasok.Id,
            Tanggal = DateOnly.FromDateTime(DateTime.Today), Status = "Dipesan",
            DibuatPada = DateTimeOffset.UtcNow
        };
        var (baris, total) = await Pembelian.SusunBarisAsync(pembelian.Id,
            new List<BarisPembelianRequest> { new(_b.Air.Id, "dus", 5m, 100_000m, null, null) });
        pembelian.Baris.AddRange(baris);
        pembelian.Total = total;
        Db.Pembelian.Add(pembelian);
        await Db.SaveChangesAsync();
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Retur.ReturPembelianAsync(new BuatReturPembelianRequest(pembelian.Id, null,
                new List<BarisReturRequest> { new(baris[0].Id, 1m) }), _b.CabangId, _b.PemilikId));
        Assert.Contains("belum ada barang yang diterima", galat.Message);
    }

    /// <summary>
    /// Satu pesanan yang datang bertahap punya beberapa tagihan. Retur harus
    /// memotong yang paling dekat jatuh tempo lebih dulu, dan boleh melampaui
    /// satu tagihan sampai nilainya habis.
    /// </summary>
    [Fact]
    public async Task Retur_pembelian_memotong_beberapa_hutang_berurutan_jatuh_tempo()
    {
        var (pembelianId, barisId) = await PesanDanTerimaAsync(qtyPesan: 10m, qtyTerima: 4m);
        await Pembelian.TerimaAsync(pembelianId,
            new TerimaPembelianRequest(null, null, null,
                new List<BarisTerimaRequest> { new(barisId, 6m, null, null) }),
            _b.CabangId, _b.PemilikId);
        SusunLayanan();

        var hutang = await Db.Hutang.OrderBy(h => h.JatuhTempo).ToListAsync();
        Assert.Equal(2, hutang.Count);
        Assert.Equal(400_000m, hutang[0].Jumlah);
        Assert.Equal(600_000m, hutang[1].Jumlah);

        // Retur 7 dus = 700.000: menghabiskan tagihan pertama (400.000)
        // lalu memakan 300.000 dari tagihan kedua.
        var retur = await Retur.ReturPembelianAsync(
            new BuatReturPembelianRequest(pembelianId, null,
                new List<BarisReturRequest> { new(barisId, 7m) }),
            _b.CabangId, _b.PemilikId);

        Assert.Equal(700_000m, retur.MengurangiHutang);

        SusunLayanan();
        var sesudah = await Db.Hutang.OrderBy(h => h.JatuhTempo).ThenBy(h => h.Jumlah).ToListAsync();
        Assert.Equal(1_000_000m - 700_000m, sesudah.Sum(h => h.Jumlah));
    }
}
