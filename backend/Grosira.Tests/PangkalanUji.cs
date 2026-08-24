using System.Text.Json;
using Grosira.Api.Data;
using Grosira.Api.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Grosira.Tests;

/// <summary>
/// Basis data sekali pakai untuk seluruh rangkaian uji.
///
/// Skemanya dibangun lewat <c>Database.Migrate()</c>, bukan lewat berkas SQL.
/// Itu disengaja: setiap kali uji dijalankan, migrasi EF Core ikut terbukti
/// benar-benar bisa membangun basis data dari nol. Kalau migrasinya rusak,
/// seluruh uji gagal di langkah pertama — jauh lebih baik daripada baru
/// ketahuan saat memasang di komputer toko.
///
/// Docker tidak dipakai (tidak terpasang di lingkungan pengembangan ini),
/// jadi basis datanya dibuat di PostgreSQL lokal dengan nama acak lalu
/// dihapus setelah selesai.
/// </summary>
public class PangkalanUji : IAsyncLifetime
{
    private string _namaDb = "";
    public string RantaiKoneksi { get; private set; } = "";

    /// <summary>
    /// Rantai koneksi ke server, bukan ke basis data uji: dipakai untuk
    /// membuat dan menghapus basis datanya.
    /// </summary>
    private string _rantaiServer = "";

    public async Task InitializeAsync()
    {
        var dasar = RantaiDasar();
        _namaDb = $"grosira_uji_{Guid.NewGuid():N}"[..24];

        var pembangun = new NpgsqlConnectionStringBuilder(dasar);
        pembangun.Database = "postgres";
        _rantaiServer = pembangun.ToString();

        pembangun.Database = _namaDb;
        RantaiKoneksi = pembangun.ToString();

        await using (var conn = new NpgsqlConnection(_rantaiServer))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{_namaDb}\"", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        await using var db = Db();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(_rantaiServer);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS \"{_namaDb}\" WITH (FORCE)", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public GrosiraDbContext Db()
        => new(new DbContextOptionsBuilder<GrosiraDbContext>()
            .UseNpgsql(RantaiKoneksi)
            .EnableSensitiveDataLogging()
            .Options);

    /// <summary>
    /// Mengosongkan seluruh data transaksi dan master, tetapi membiarkan
    /// skemanya. Dipanggil di awal tiap uji supaya tidak ada uji yang
    /// hasilnya bergantung pada uji sebelumnya.
    ///
    /// Penomoran ikut dikosongkan agar nomor dokumen selalu mulai dari 00001,
    /// sehingga uji bisa memeriksa nomor tanpa menebak urutan jalannya.
    /// </summary>
    public async Task BersihkanAsync()
    {
        await using var db = Db();
        await db.Database.ExecuteSqlRawAsync("""
            TRUNCATE pengiriman_baris, pengiriman,
                     penerimaan_baris, penerimaan,
                     retur_penjualan_baris, retur_penjualan,
                     retur_pembelian_baris, retur_pembelian,
                     kas_mutasi, shift_kasir,
                     hutang_pembayaran, hutang, piutang_pembayaran, piutang,
                     penjualan_baris, penjualan, pembelian_baris, pembelian,
                     opname_baris, opname, kartu_stok, stok, aturan_harga,
                     produk_satuan, produk, pelanggan, pemasok, gudang, kategori,
                     level_harga, pengguna, cabang, penomoran
            RESTART IDENTITY CASCADE;
            """);
    }

    /// <summary>
    /// Rantai koneksi diambil dari lingkungan bila ada, lalu dari
    /// appsettings.Development.json milik API. Sandi tidak pernah ditulis di
    /// berkas uji, karena berkas uji ikut masuk repositori.
    /// </summary>
    private static string RantaiDasar()
    {
        var dariLingkungan = Environment.GetEnvironmentVariable("GROSIRA_UJI_KONEKSI");
        if (!string.IsNullOrWhiteSpace(dariLingkungan)) return dariLingkungan;

        var berkas = CariAppSettings()
            ?? throw new InvalidOperationException(
                "Tidak menemukan appsettings.Development.json. Atur GROSIRA_UJI_KONEKSI " +
                "berisi rantai koneksi PostgreSQL untuk menjalankan uji.");

        using var doc = JsonDocument.Parse(File.ReadAllText(berkas));
        return doc.RootElement.GetProperty("ConnectionStrings").GetProperty("Grosira").GetString()!;
    }

    private static string? CariAppSettings()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var calon = Path.Combine(dir.FullName, "Grosira.Api", "appsettings.Development.json");
            if (File.Exists(calon)) return calon;
            dir = dir.Parent;
        }
        return null;
    }
}

[CollectionDefinition("basisdata")]
public class KoleksiBasisData : ICollectionFixture<PangkalanUji> { }

/// <summary>Induk semua kelas uji: menyiapkan layanan di atas satu DbContext.</summary>
[Collection("basisdata")]
public abstract class UjiDenganBasisData : IAsyncLifetime
{
    protected readonly PangkalanUji Pangkalan;
    protected GrosiraDbContext Db = null!;

    protected LayananStok Stok = null!;
    protected LayananHarga Harga = null!;
    protected LayananPenomoran Nomor = null!;
    protected LayananShift Shift = null!;
    protected LayananPenjualan Penjualan = null!;
    protected LayananRetur Retur = null!;
    protected LayananPembelian Pembelian = null!;
    protected LayananPengiriman Pengiriman = null!;

    protected UjiDenganBasisData(PangkalanUji pangkalan) => Pangkalan = pangkalan;

    public async Task InitializeAsync()
    {
        await Pangkalan.BersihkanAsync();
        SusunLayanan();
        await SiapkanAsync();
    }

    /// <summary>
    /// Membuat DbContext baru beserta layanannya. Dipakai uji yang perlu
    /// memastikan data benar-benar tersimpan, bukan sekadar masih tersimpan
    /// di pelacak perubahan EF.
    /// </summary>
    protected void SusunLayanan()
    {
        Db?.Dispose();
        Db = Pangkalan.Db();
        Stok = new LayananStok(Db);
        Harga = new LayananHarga(Db);
        Nomor = new LayananPenomoran(Db);
        Shift = new LayananShift(Db, Nomor);
        Penjualan = new LayananPenjualan(Db, Stok, Harga, Nomor, Shift);
        Retur = new LayananRetur(Db, Stok, Nomor, Shift);
        Pembelian = new LayananPembelian(Db, Stok, Nomor);
        Pengiriman = new LayananPengiriman(Db, Nomor);
    }

    protected virtual Task SiapkanAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        Db?.Dispose();
        return Task.CompletedTask;
    }
}
