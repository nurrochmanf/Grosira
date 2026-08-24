using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Tests;

/// <summary>
/// "Satu input, empat pembaruan": stok, piutang, laba, dan nota dalam satu
/// transaksi basis data. Yang diuji di sini terutama sifat semua-atau-tidak
/// sama sekali — kegagalan di tengah tidak boleh meninggalkan separuh nota.
/// </summary>
public class UjiLayananPenjualan : UjiDenganBasisData
{
    private Benih _b = null!;
    public UjiLayananPenjualan(PangkalanUji p) : base(p) { }

    protected override async Task SiapkanAsync()
    {
        _b = await Benih.TanamAsync(Db);
        await _b.IsiStokAsync(Stok, Db, qtyDasar: 1000m, hargaPokokDasar: 2000m);
    }

    private BuatPenjualanRequest Nota(decimal qty, string satuan = "botol",
        string metode = "Tunai", decimal dibayar = 1_000_000m, Guid? pelangganId = null,
        decimal? hargaManual = null, string? kunci = null) => new(
            pelangganId, metode, 0m, dibayar, kunci, null,
            new List<BarisPenjualanRequest> { new(_b.Air.Id, satuan, qty, hargaManual, 0m) });

    [Fact]
    public async Task Nota_tunai_mengurangi_stok_menulis_kartu_stok_dan_menghitung_laba()
    {
        var hasil = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);

        Assert.Equal(30_000m, hasil.Total);                 // 10 x 3000
        Assert.Equal(10_000m, hasil.LabaKotor);             // 30.000 - (10 x 2000)
        Assert.Equal(970_000m, hasil.Kembalian);
        Assert.StartsWith("NJ/", hasil.Nomor);

        SusunLayanan();
        Assert.Equal(990m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));

        var kartu = await Db.KartuStok.Where(k => k.Jenis == "Penjualan").ToListAsync();
        var baris = Assert.Single(kartu);
        Assert.Equal(10m, baris.QtyKeluar);
        Assert.Equal(990m, baris.SaldoDasar);
        Assert.Equal(hasil.Nomor, baris.ReferensiNomor);
    }

    [Fact]
    public async Task Satuan_dus_mengurangi_stok_sebanyak_isinya()
    {
        await Penjualan.BuatAsync(Nota(2m, "dus", dibayar: 500_000m), _b.CabangId, _b.KasirId);

        SusunLayanan();
        Assert.Equal(1000m - 96m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
    }

    [Fact]
    public async Task Nota_dengan_kunci_idempotensi_yang_sama_tidak_melahirkan_nota_kembar()
    {
        var kunci = Guid.NewGuid().ToString();
        var satu = await Penjualan.BuatAsync(Nota(5m, kunci: kunci), _b.CabangId, _b.KasirId);
        var dua = await Penjualan.BuatAsync(Nota(5m, kunci: kunci), _b.CabangId, _b.KasirId);

        Assert.Equal(satu.Id, dua.Id);

        SusunLayanan();
        Assert.Equal(1, await Db.Penjualan.CountAsync());
        Assert.Equal(995m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));  // hanya sekali potong
    }

    [Fact]
    public async Task Penjualan_tempo_melahirkan_piutang_dan_tidak_menerima_uang()
    {
        var hasil = await Penjualan.BuatAsync(
            Nota(10m, metode: "Tempo", dibayar: 0m, pelangganId: _b.Grosir.Id),
            _b.CabangId, _b.KasirId);

        Assert.Equal(0m, hasil.Dibayar);
        Assert.Equal(0m, hasil.Kembalian);
        Assert.NotNull(hasil.JatuhTempo);

        SusunLayanan();
        var piutang = Assert.Single(await Db.Piutang.ToListAsync());
        Assert.Equal(hasil.Total, piutang.Jumlah);
        Assert.Equal(0m, piutang.Terbayar);
        Assert.Equal("Terbuka", piutang.Status);
    }

    [Fact]
    public async Task Penjualan_tempo_tanpa_pelanggan_ditolak()
    {
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BuatAsync(Nota(1m, metode: "Tempo", dibayar: 0m), _b.CabangId, _b.KasirId));
        Assert.Contains("harus memilih pelanggan", galat.Message);
    }

    [Fact]
    public async Task Limit_kredit_terlampaui_ditolak_dan_stok_tidak_berkurang()
    {
        // Limit Agen Grosir 500.000; 200 botol x 3000 = 600.000
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BuatAsync(Nota(200m, metode: "Tempo", dibayar: 0m, pelangganId: _b.Grosir.Id),
                _b.CabangId, _b.KasirId));
        Assert.Contains("Limit kredit", galat.Message);

        SusunLayanan();
        Assert.Equal(1000m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
        Assert.Empty(await Db.Penjualan.ToListAsync());
        Assert.Empty(await Db.KartuStok.Where(k => k.Jenis == "Penjualan").ToListAsync());
    }

    [Fact]
    public async Task Stok_tidak_cukup_ditolak_dan_tidak_ada_yang_tersimpan_setengah_jalan()
    {
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BuatAsync(Nota(5000m), _b.CabangId, _b.KasirId));
        Assert.Contains("tidak cukup", galat.Message);

        SusunLayanan();
        Assert.Equal(1000m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
        Assert.Empty(await Db.Penjualan.ToListAsync());
    }

    [Fact]
    public async Task Pembayaran_kurang_ditolak()
    {
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BuatAsync(Nota(10m, dibayar: 10_000m), _b.CabangId, _b.KasirId));
        Assert.Contains("Pembayaran kurang", galat.Message);
    }

    [Fact]
    public async Task Harga_manual_di_bawah_harga_minimum_ditolak()
    {
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BuatAsync(Nota(10m, hargaManual: 2000m), _b.CabangId, _b.KasirId));
        Assert.Contains("di bawah harga minimum", galat.Message);
    }

    [Fact]
    public async Task Harga_manual_di_atas_minimum_diterima_dan_ditandai_manual()
    {
        var hasil = await Penjualan.BuatAsync(Nota(10m, hargaManual: 2800m), _b.CabangId, _b.KasirId);

        Assert.Equal(28_000m, hasil.Total);
        Assert.Equal("Manual", hasil.Baris.Single().SumberHarga);
    }

    [Fact]
    public async Task Pembatalan_mengembalikan_stok_sebagai_penyesuaian_bukan_retur()
    {
        var nota = await Penjualan.BuatAsync(Nota(10m), _b.CabangId, _b.KasirId);

        SusunLayanan();
        await Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "salah pindai");

        SusunLayanan();
        Assert.Equal(1000m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));

        var kembali = Assert.Single(await Db.KartuStok.Where(k => k.Jenis == "Penyesuaian").ToListAsync());
        Assert.Equal(10m, kembali.QtyMasuk);

        var sesudah = await Db.Penjualan.FirstAsync(p => p.Id == nota.Id);
        Assert.Equal("Batal", sesudah.Status);
        Assert.Equal("salah pindai", sesudah.AlasanBatal);
        Assert.Equal(_b.PemilikId, sesudah.DibatalkanOleh);
    }

    [Fact]
    public async Task Pembatalan_membatalkan_piutangnya()
    {
        var nota = await Penjualan.BuatAsync(
            Nota(10m, metode: "Tempo", dibayar: 0m, pelangganId: _b.Grosir.Id),
            _b.CabangId, _b.KasirId);

        SusunLayanan();
        await Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "batal pesan");

        SusunLayanan();
        Assert.Equal("Batal", (await Db.Piutang.FirstAsync()).Status);
    }

    [Fact]
    public async Task Pembatalan_tanpa_alasan_ditolak()
    {
        var nota = await Penjualan.BuatAsync(Nota(1m), _b.CabangId, _b.KasirId);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "   "));
        Assert.Contains("Alasan pembatalan wajib", galat.Message);
    }

    [Fact]
    public async Task Nota_yang_sudah_dibatalkan_tidak_bisa_dibatalkan_lagi()
    {
        var nota = await Penjualan.BuatAsync(Nota(1m), _b.CabangId, _b.KasirId);
        SusunLayanan();
        await Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "salah");

        SusunLayanan();
        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "salah lagi"));
        Assert.Contains("sudah dibatalkan", galat.Message);
    }

    [Fact]
    public async Task Nota_yang_piutangnya_sudah_dibayar_sebagian_tidak_bisa_dibatalkan()
    {
        var nota = await Penjualan.BuatAsync(
            Nota(10m, metode: "Tempo", dibayar: 0m, pelangganId: _b.Grosir.Id),
            _b.CabangId, _b.KasirId);

        SusunLayanan();
        var piutang = await Db.Piutang.FirstAsync();
        piutang.Terbayar = 10_000m;
        await Db.SaveChangesAsync();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BatalkanAsync(nota.Id, _b.CabangId, _b.PemilikId, "coba batal"));
        Assert.Contains("sudah dibayar", galat.Message);
    }

    [Fact]
    public async Task Nota_cabang_lain_tidak_bisa_dibatalkan()
    {
        var nota = await Penjualan.BuatAsync(Nota(1m), _b.CabangId, _b.KasirId);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Penjualan.BatalkanAsync(nota.Id, Guid.NewGuid(), _b.PemilikId, "salah"));
        Assert.Contains("tidak ditemukan", galat.Message);
    }
}
