using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Tests;

/// <summary>
/// Enam jenjang aturan harga. Ini bagian aplikasi yang paling mudah rusak
/// tanpa ketahuan: salah urutan satu tingkat tidak membuat apa pun gagal
/// dijalankan, hanya membuat setiap nota berikutnya salah harga.
/// </summary>
public class UjiLayananHarga : UjiDenganBasisData
{
    private Benih _b = null!;
    public UjiLayananHarga(PangkalanUji p) : base(p) { }

    protected override async Task SiapkanAsync() => _b = await Benih.TanamAsync(Db);

    private async Task<decimal> HargaAsync(decimal qty, ProdukSatuan satuan, Guid? pelangganId = null)
    {
        var hasil = await Harga.HitungAsync(_b.Air.Id, qty * satuan.Faktor, pelangganId,
            satuan.Faktor, satuan.Id);
        return hasil.HargaSatuan;
    }

    private async Task<string> SumberAsync(decimal qty, ProdukSatuan satuan, Guid? pelangganId = null)
    {
        var hasil = await Harga.HitungAsync(_b.Air.Id, qty * satuan.Faktor, pelangganId,
            satuan.Faktor, satuan.Id);
        return hasil.Sumber;
    }

    [Fact]
    public async Task Tanpa_aturan_memakai_harga_jual_dasar_produk()
    {
        Assert.Equal(3000m, await HargaAsync(1, _b.Botol));
        Assert.Equal(144_000m, await HargaAsync(1, _b.Dus));   // 48 x 3000
        Assert.Equal("Dasar", await SumberAsync(1, _b.Botol));
    }

    /// <summary>
    /// Inti permintaan yang melahirkan kolom satuan_id: membeli 48 botol
    /// satuan tidak sama dengan membeli 1 dus berisi 48, walaupun jumlah
    /// barangnya persis sama.
    /// </summary>
    [Fact]
    public async Task Aturan_terikat_satuan_hanya_berlaku_untuk_satuan_itu()
    {
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2750m, satuanId: _b.Dus.Id, qtyMinDasar: 48m));
        await Db.SaveChangesAsync();

        Assert.Equal(132_000m, await HargaAsync(1, _b.Dus));      // 48 x 2750
        Assert.Equal(3000m, await HargaAsync(48, _b.Botol));      // tetap harga dasar
        Assert.Equal("Umum per satuan", await SumberAsync(1, _b.Dus));
        Assert.Equal("Dasar", await SumberAsync(48, _b.Botol));
    }

    [Fact]
    public async Task Aturan_tanpa_satuan_berlaku_untuk_semua_satuan()
    {
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2800m));
        await Db.SaveChangesAsync();

        Assert.Equal(2800m, await HargaAsync(1, _b.Botol));
        Assert.Equal(67_200m, await HargaAsync(1, _b.Krat));      // 24 x 2800
        Assert.Equal(134_400m, await HargaAsync(1, _b.Dus));      // 48 x 2800
    }

    [Fact]
    public async Task Aturan_satuan_mengalahkan_aturan_tanpa_satuan_pada_tingkat_yang_sama()
    {
        Db.AturanHarga.AddRange(
            _b.Aturan(hargaDasar: 2900m),                                  // umum, semua satuan
            _b.Aturan(hargaDasar: 2750m, satuanId: _b.Dus.Id));            // umum, khusus dus
        await Db.SaveChangesAsync();

        Assert.Equal(132_000m, await HargaAsync(1, _b.Dus));   // yang khusus dus menang
        Assert.Equal(2900m, await HargaAsync(1, _b.Botol));    // botol tetap ke yang umum
    }

    [Fact]
    public async Task Harga_level_mengalahkan_harga_umum()
    {
        Db.AturanHarga.AddRange(
            _b.Aturan(hargaDasar: 2900m),
            _b.Aturan(hargaDasar: 2700m, levelId: _b.LevelGrosir.Id));
        await Db.SaveChangesAsync();

        Assert.Equal(2900m, await HargaAsync(1, _b.Botol, _b.Umum.Id));    // tanpa level
        Assert.Equal(2700m, await HargaAsync(1, _b.Botol, _b.Grosir.Id));  // level Grosir
        Assert.Equal("Level", await SumberAsync(1, _b.Botol, _b.Grosir.Id));
    }

    [Fact]
    public async Task Harga_khusus_pelanggan_mengalahkan_harga_level()
    {
        Db.AturanHarga.AddRange(
            _b.Aturan(hargaDasar: 2700m, levelId: _b.LevelGrosir.Id),
            _b.Aturan(hargaDasar: 2600m, pelangganId: _b.Grosir.Id));
        await Db.SaveChangesAsync();

        Assert.Equal(2600m, await HargaAsync(1, _b.Botol, _b.Grosir.Id));
        Assert.Equal("Khusus", await SumberAsync(1, _b.Botol, _b.Grosir.Id));
    }

    /// <summary>
    /// Sumbu "siapa yang membeli" diperiksa lebih dulu daripada sumbu satuan.
    /// Kesepakatan dengan seorang pelanggan memang dibuat untuk menimpa daftar
    /// harga, termasuk daftar harga per dus.
    /// </summary>
    [Fact]
    public async Task Harga_khusus_pelanggan_tanpa_satuan_mengalahkan_harga_umum_per_satuan()
    {
        Db.AturanHarga.AddRange(
            _b.Aturan(hargaDasar: 2750m, satuanId: _b.Dus.Id),      // umum, khusus dus
            _b.Aturan(hargaDasar: 2650m, pelangganId: _b.Grosir.Id)); // khusus pelanggan, semua satuan
        await Db.SaveChangesAsync();

        Assert.Equal(127_200m, await HargaAsync(1, _b.Dus, _b.Grosir.Id));  // 48 x 2650
        Assert.Equal(132_000m, await HargaAsync(1, _b.Dus));                // pembeli lain tetap 2750
    }

    [Fact]
    public async Task Diambil_ambang_kuantitas_terbesar_yang_terpenuhi()
    {
        Db.AturanHarga.AddRange(
            _b.Aturan(hargaDasar: 2900m, qtyMinDasar: 10m),
            _b.Aturan(hargaDasar: 2800m, qtyMinDasar: 50m),
            _b.Aturan(hargaDasar: 2700m, qtyMinDasar: 100m));
        await Db.SaveChangesAsync();

        Assert.Equal(3000m, await HargaAsync(5, _b.Botol));     // belum sampai ambang mana pun
        Assert.Equal(2900m, await HargaAsync(10, _b.Botol));
        Assert.Equal(2800m, await HargaAsync(60, _b.Botol));
        Assert.Equal(2700m, await HargaAsync(150, _b.Botol));
    }

    [Fact]
    public async Task Harga_tidak_pernah_turun_di_bawah_harga_minimum()
    {
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2000m));   // di bawah minimum 2500
        await Db.SaveChangesAsync();

        var hasil = await Harga.HitungAsync(_b.Air.Id, 1m, null, 1m, _b.Botol.Id);
        Assert.Equal(2500m, hasil.HargaSatuan);
        Assert.True(hasil.KenaHargaMinimum);
    }

    [Fact]
    public async Task Aturan_nonaktif_diabaikan()
    {
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2800m, aktif: false));
        await Db.SaveChangesAsync();

        Assert.Equal(3000m, await HargaAsync(1, _b.Botol));
    }

    [Fact]
    public async Task Aturan_yang_masa_berlakunya_sudah_lewat_diabaikan()
    {
        var hariIni = DateOnly.FromDateTime(DateTime.UtcNow);
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2600m, sampai: hariIni.AddDays(-1)));
        await Db.SaveChangesAsync();

        Assert.Equal(3000m, await HargaAsync(1, _b.Botol));
    }

    [Fact]
    public async Task Aturan_yang_masa_berlakunya_belum_mulai_diabaikan()
    {
        var hariIni = DateOnly.FromDateTime(DateTime.UtcNow);
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2600m, mulai: hariIni.AddDays(1)));
        await Db.SaveChangesAsync();

        Assert.Equal(3000m, await HargaAsync(1, _b.Botol));
    }

    /// <summary>
    /// Mencatat batasan yang masih ada, bukan perilaku yang diinginkan.
    ///
    /// Indeks unik ux_aturan_harga_sasaran tidak menyertakan masa berlaku,
    /// sehingga harga promo berjangka untuk sasaran yang sama dengan harga
    /// yang sedang berlaku akan ditolak basis data. Akibatnya kolom
    /// berlaku_mulai/berlaku_sampai belum bisa dipakai untuk keperluan yang
    /// paling lazim: "minggu ini saja, harganya sekian".
    ///
    /// Uji ini sengaja dibiarkan menegaskan keadaan sekarang supaya
    /// batasannya tidak terlupakan. Begitu diperbaiki, uji ini yang pertama
    /// gagal dan harus diganti dengan uji promo yang sesungguhnya.
    /// </summary>
    [Fact]
    public async Task BATASAN_promo_berjangka_pada_sasaran_yang_sama_masih_ditolak()
    {
        var hariIni = DateOnly.FromDateTime(DateTime.UtcNow);
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2900m));                       // harga berjalan
        await Db.SaveChangesAsync();

        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2700m,                          // promo seminggu
            mulai: hariIni, sampai: hariIni.AddDays(7)));

        var galat = await Assert.ThrowsAsync<DbUpdateException>(() => Db.SaveChangesAsync());
        Assert.Contains("ux_aturan_harga_sasaran", galat.InnerException?.Message ?? "");
    }

    [Fact]
    public async Task Aturan_yang_sedang_berlaku_dipakai()
    {
        var hariIni = DateOnly.FromDateTime(DateTime.UtcNow);
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: 2800m,
            mulai: hariIni.AddDays(-1), sampai: hariIni.AddDays(1)));
        await Db.SaveChangesAsync();

        Assert.Equal(2800m, await HargaAsync(1, _b.Botol));
    }

    /// <summary>
    /// Harga per dus yang tidak habis dibagi isinya harus kembali utuh saat
    /// dikalikan lagi. Inilah alasan harga_dasar disimpan dengan empat angka
    /// di belakang koma: dengan dua angka, Rp 70.000 per krat kembali menjadi
    /// Rp 70.000,08 di layar kasir.
    /// </summary>
    [Fact]
    public async Task Harga_per_satuan_yang_tidak_habis_dibagi_kembali_utuh()
    {
        var perBotol = Math.Round(70_000m / 24m, 4, MidpointRounding.AwayFromZero); // 2916,6667
        Db.AturanHarga.Add(_b.Aturan(hargaDasar: perBotol, satuanId: _b.Krat.Id));
        await Db.SaveChangesAsync();

        Assert.Equal(70_000m, await HargaAsync(1, _b.Krat));
    }

    [Fact]
    public async Task Harga_manual_di_bawah_minimum_ditolak()
    {
        Assert.False(await Harga.HargaManualDiizinkanAsync(_b.Air.Id, 2400m));
        Assert.True(await Harga.HargaManualDiizinkanAsync(_b.Air.Id, 2500m));
        Assert.True(await Harga.HargaManualDiizinkanAsync(_b.Air.Id, 5000m));
    }
}
