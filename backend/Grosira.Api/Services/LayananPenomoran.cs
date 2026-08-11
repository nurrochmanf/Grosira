using Grosira.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Grosira.Api.Services;

/// <summary>Nomor dokumen dibuat di basis data agar aman saat banyak kasir bekerja bersamaan.</summary>
public class LayananPenomoran
{
    private readonly GrosiraDbContext _db;
    public LayananPenomoran(GrosiraDbContext db) => _db = db;

    public async Task<string> BerikutnyaAsync(string prefiks, CancellationToken ct = default)
    {
        var periode = DateTime.UtcNow.ToString("yyyyMM");
        var conn = _db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT nomor_berikutnya(@p, @r)";
        if (_db.Database.CurrentTransaction is not null)
            cmd.Transaction = _db.Database.CurrentTransaction.GetDbTransaction();
        cmd.Parameters.Add(new NpgsqlParameter("p", prefiks));
        cmd.Parameters.Add(new NpgsqlParameter("r", periode));

        var hasil = await cmd.ExecuteScalarAsync(ct);
        return (string)hasil!;
    }
}
