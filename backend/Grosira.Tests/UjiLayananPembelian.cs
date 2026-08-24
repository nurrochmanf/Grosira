using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Tests;

/// <summary>
/// Penerimaan bertahap: satu pesanan boleh datang berkali-kali, dan tiap
/// kedatangan melahirkan hutangnya sendiri. Yang dijaga di sini adalah
/// hubungan antara tiga angka yang mudah lepas satu sama lain — sisa pesanan,
/// saldo stok, dan nilai tagihan.
/// </summary>
public class UjiLayananPembelian : UjiDenganBasisData
{
    private Benih _b = null!;
    public UjiLayananPembelian(PangkalanUji p) : base(p) { }

    protected override async Task SiapkanAsync() => _b = await Benih.TanamAsync(Db);

    private async Task<(Pembelian Pesanan, Guid BarisId)> PesanAsync(
        decimal qty, decimal hargaSatuan = 100_000m, string satuan = "dus")
    {
        var pembelian = new Pembelian
        {
            Id = Guid.NewGuid(), Nomor = await Nomor.BerikutnyaAsync("PB"),
            CabangId = _b.CabangId, PemasokId = _b.Pemasok.Id,
            Tanggal = DateOnly.FromDateTime(DateTime.Today),
            JatuhTempo = DateOnly.FromDateTime(DateTime.Today).AddDays(14),
            Status = "Dipesan", DibuatOleh = _b.PemilikId, DibuatPada = DateTimeOffset.UtcNow
        };
        var (baris, total) = await Pembelian.SusunBarisAsync(pembelian.Id,
            new List<BarisPembelianRequest> { new(_b.Air.Id, satuan, qty, hargaSatuan, null, null) });
        pembelian.Baris.AddRange(baris);
        pembelian.Total = total;
        Db.Pembelian.Add(pembelian);
        await Db.SaveChangesAsync();
        return (pembelian, baris[0].Id);
    }

    private Task<Penerimaan> TerimaAsync(Guid pembelianId, Guid barisId, decimal qty,
        string? suratJalan = null)
        => Pembelian.TerimaAsync(pembelianId,
            new TerimaPembelianRequest(null, suratJalan, null,
                new List<BarisTerimaRequest> { new(barisId, qty, null, null) }),
            _b.CabangId, _b.PemilikId);

    [Fact]
    public async Task Penerimaan_sebagian_menandai_pesanan_Sebagian_dan_menagih_sebesar_yang_datang()
    {
        var (pesanan, barisId) = await PesanAsync(20m);
        SusunLayanan();

        var penerimaan = await TerimaAsync(pesanan.Id, barisId, 12m, "SJ-991");
        Assert.Equal(1_200_000m, penerimaan.Total);
        Assert.StartsWith("PN/", penerimaan.Nomor);

        SusunLayanan();
        var sesudah = await Db.Pembelian.Include(p => p.Baris).FirstAsync(p => p.Id == pesanan.Id);
        Assert.Equal("Sebagian", sesudah.Status);
        Assert.Equal(12m, sesudah.Baris[0].QtyDiterima);
        Assert.Equal(12m * 48m, sesudah.Baris[0].QtyDasarDiterima);

        Assert.Equal(12m * 48m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));

        var hutang = Assert.Single(await Db.Hutang.ToListAsync());
        Assert.Equal(1_200_000m, hutang.Jumlah);
        Assert.Equal(penerimaan.Id, hutang.PenerimaanId);
    }

    [Fact]
    public async Task Sisa_yang_datang_kemudian_melahirkan_hutang_kedua_dan_melunasi_pesanan()
    {
        var (pesanan, barisId) = await PesanAsync(20m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 12m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 8m);

        SusunLayanan();
        var sesudah = await Db.Pembelian.Include(p => p.Baris).FirstAsync(p => p.Id == pesanan.Id);
        Assert.Equal("Diterima", sesudah.Status);
        Assert.Equal(20m, sesudah.Baris[0].QtyDiterima);

        var hutang = await Db.Hutang.OrderBy(h => h.Jumlah).ToListAsync();
        Assert.Equal(2, hutang.Count);
        Assert.Equal(new[] { 800_000m, 1_200_000m }, hutang.Select(h => h.Jumlah).ToArray());
        Assert.Equal(20m * 48m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
    }

    [Fact]
    public async Task Menerima_lebih_banyak_dari_sisa_pesanan_ditolak()
    {
        var (pesanan, barisId) = await PesanAsync(20m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 12m);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(
            () => TerimaAsync(pesanan.Id, barisId, 10m));
        Assert.Contains("menyisakan 8", galat.Message);

        SusunLayanan();
        Assert.Equal(12m * 48m, await Stok.SaldoAsync(_b.CabangId, _b.Air.Id));
        Assert.Single(await Db.Penerimaan.ToListAsync());
    }

    [Fact]
    public async Task Menerima_pesanan_yang_sudah_lengkap_ditolak()
    {
        var (pesanan, barisId) = await PesanAsync(5m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 5m);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(
            () => TerimaAsync(pesanan.Id, barisId, 1m));
        Assert.Contains("sudah diterima sebelumnya", galat.Message);
    }

    [Fact]
    public async Task Penerimaan_tanpa_kuantitas_ditolak()
    {
        var (pesanan, barisId) = await PesanAsync(5m);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Pembelian.TerimaAsync(pesanan.Id,
                new TerimaPembelianRequest(null, null, null,
                    new List<BarisTerimaRequest> { new(barisId, 0m, null, null) }),
                _b.CabangId, _b.PemilikId));
        Assert.Contains("Tidak ada barang yang ditandai diterima", galat.Message);
    }

    /// <summary>
    /// Ini jalur yang dulu gagal dengan DbUpdateConcurrencyException karena
    /// koleksi navigasi ikut dikosongkan. Diuji agar tidak kembali lagi.
    /// </summary>
    [Fact]
    public async Task Isi_pesanan_bisa_diganti_selama_barangnya_belum_datang()
    {
        var (pesanan, _) = await PesanAsync(3m);
        SusunLayanan();

        var hasil = await Pembelian.UbahAsync(pesanan.Id,
            new UbahPembelianRequest(_b.Pemasok.Id, null, "salah ketik",
                new List<BarisPembelianRequest> { new(_b.Air.Id, "dus", 7m, 100_000m, null, null) }),
            _b.CabangId);

        Assert.Equal(700_000m, hasil.Total);

        SusunLayanan();
        var sesudah = await Db.Pembelian.Include(p => p.Baris).FirstAsync(p => p.Id == pesanan.Id);
        var baris = Assert.Single(sesudah.Baris);
        Assert.Equal(7m, baris.Qty);
        Assert.Equal("salah ketik", sesudah.Catatan);
    }

    [Fact]
    public async Task Pesanan_yang_sudah_ada_barang_datang_tidak_bisa_diubah()
    {
        var (pesanan, barisId) = await PesanAsync(10m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 2m);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Pembelian.UbahAsync(pesanan.Id,
                new UbahPembelianRequest(_b.Pemasok.Id, null, null,
                    new List<BarisPembelianRequest> { new(_b.Air.Id, "dus", 1m, 100_000m, null, null) }),
                _b.CabangId));
        Assert.Contains("tidak bisa diubah", galat.Message);
    }

    [Fact]
    public async Task Pesanan_yang_sudah_ada_barang_datang_tidak_bisa_dibatalkan()
    {
        var (pesanan, barisId) = await PesanAsync(10m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 2m);
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Pembelian.BatalkanAsync(pesanan.Id, _b.CabangId, _b.PemilikId, "batal saja"));
        Assert.Contains("tidak bisa dibatalkan", galat.Message);
    }

    [Fact]
    public async Task Pesanan_bisa_dibatalkan_dengan_alasan_dan_menolak_alasan_kosong()
    {
        var (pesanan, _) = await PesanAsync(3m);
        SusunLayanan();

        var kosong = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Pembelian.BatalkanAsync(pesanan.Id, _b.CabangId, _b.PemilikId, "  "));
        Assert.Contains("Alasan pembatalan pesanan wajib", kosong.Message);

        SusunLayanan();
        await Pembelian.BatalkanAsync(pesanan.Id, _b.CabangId, _b.PemilikId, "pemasok kehabisan");

        SusunLayanan();
        var sesudah = await Db.Pembelian.FirstAsync(p => p.Id == pesanan.Id);
        Assert.Equal("Batal", sesudah.Status);
        Assert.Equal("pemasok kehabisan", sesudah.AlasanBatal);
        Assert.Equal(_b.PemilikId, sesudah.DibatalkanOleh);
    }

    [Fact]
    public async Task Pesanan_yang_sudah_dibatalkan_tidak_bisa_diterima()
    {
        var (pesanan, barisId) = await PesanAsync(3m);
        SusunLayanan();
        await Pembelian.BatalkanAsync(pesanan.Id, _b.CabangId, _b.PemilikId, "batal");
        SusunLayanan();

        var galat = await Assert.ThrowsAsync<InvalidOperationException>(
            () => TerimaAsync(pesanan.Id, barisId, 1m));
        Assert.Contains("sudah dibatalkan", galat.Message);
    }

    [Fact]
    public async Task Penerimaan_memperbarui_harga_pokok_rata_rata_bergerak()
    {
        // 10 dus @ 100.000 = 1.000.000 untuk 480 botol -> 2083,3333 per botol
        var (pesanan, barisId) = await PesanAsync(10m, 100_000m);
        SusunLayanan();
        await TerimaAsync(pesanan.Id, barisId, 10m);

        SusunLayanan();
        var produk = await Db.Produk.FirstAsync(p => p.Id == _b.Air.Id);
        Assert.Equal(Math.Round(100_000m / 48m, 4, MidpointRounding.AwayFromZero), produk.HargaPokokRata);
    }

    /// <summary>
    /// Penjaga jebakan nilai bawaan EF: kolom yang punya DEFAULT di basis data
    /// harus tetap menyimpan nilai yang dikirim aplikasi, termasuk ketika
    /// nilainya kebetulan sama dengan nilai bawaan CLR. Tanpa
    /// ValueGeneratedNever() pada pemetaan, menyimpan Aktif = false justru
    /// menghasilkan true karena EF menghilangkan kolomnya dari INSERT.
    /// </summary>
    [Fact]
    public async Task Nilai_bawaan_basis_data_tidak_menimpa_nilai_yang_dikirim_aplikasi()
    {
        var produk = new Produk
        {
            Id = Guid.NewGuid(), Kode = "NONAKTIF", Nama = "Barang nonaktif",
            SatuanDasar = "pcs", HargaJualDasar = 1000m, HargaMinimum = 0m,
            Aktif = false          // DEFAULT true di basis data
        };
        var pelanggan = new Pelanggan
        {
            Id = Guid.NewGuid(), Kode = "NON", Nama = "Pelanggan nonaktif",
            Aktif = false, TempoHari = 0, LimitKredit = 0m
        };
        Db.Produk.Add(produk);
        Db.Pelanggan.Add(pelanggan);
        await Db.SaveChangesAsync();

        SusunLayanan();
        Assert.False((await Db.Produk.FirstAsync(p => p.Id == produk.Id)).Aktif);
        Assert.False((await Db.Pelanggan.FirstAsync(p => p.Id == pelanggan.Id)).Aktif);
    }

    /// <summary>Nomor dokumen dibuat basis data dan harus berurut tanpa lompat.</summary>
    [Fact]
    public async Task Nomor_dokumen_berurut_per_prefiks()
    {
        Assert.EndsWith("00001", await Nomor.BerikutnyaAsync("XX"));
        Assert.EndsWith("00002", await Nomor.BerikutnyaAsync("XX"));
        Assert.EndsWith("00001", await Nomor.BerikutnyaAsync("YY"));
        Assert.EndsWith("00003", await Nomor.BerikutnyaAsync("XX"));
    }
}
