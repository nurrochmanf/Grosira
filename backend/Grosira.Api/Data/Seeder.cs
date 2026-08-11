using Grosira.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Data;

public static class Seeder
{
    private const string SandiDemo = "grosira123";

    /// <summary>
    /// Membuat pengguna demo bila belum ada. Hash sandi dibuat di sini
    /// supaya tidak perlu menempelkan hash mentah di berkas SQL.
    /// </summary>
    public static async Task PastikanPenggunaDemoAsync(GrosiraDbContext db, ILogger logger)
    {
        if (!await db.Database.CanConnectAsync())
        {
            logger.LogWarning("Basis data belum dapat dihubungi. Lewati pembuatan pengguna demo.");
            return;
        }

        if (await db.Pengguna.AnyAsync()) return;

        var cabang = await db.Cabang.FirstOrDefaultAsync();
        if (cabang is null)
        {
            logger.LogWarning("Tabel cabang kosong. Jalankan db/002_seed.sql terlebih dahulu.");
            return;
        }

        var hash = BCrypt.Net.BCrypt.HashPassword(SandiDemo);

        db.Pengguna.AddRange(
            new Pengguna
            {
                Id = Guid.NewGuid(), CabangId = cabang.Id, Nama = "Hendra (Pemilik)",
                Username = "pemilik", PasswordHash = hash, Peran = "Pemilik",
                DibuatPada = DateTimeOffset.UtcNow
            },
            new Pengguna
            {
                Id = Guid.NewGuid(), CabangId = cabang.Id, Nama = "Sari (Kasir)",
                Username = "kasir", PasswordHash = hash, Peran = "Kasir",
                DibuatPada = DateTimeOffset.UtcNow
            });

        await db.SaveChangesAsync();
        logger.LogInformation("Pengguna demo dibuat: pemilik / kasir (sandi: {Sandi})", SandiDemo);
    }
}
