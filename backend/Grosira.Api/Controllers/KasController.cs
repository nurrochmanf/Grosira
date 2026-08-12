using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Grosira.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

/// <summary>
/// Uang keluar-masuk laci yang bukan berasal dari penjualan: beli galon, bayar
/// parkir, kasbon karyawan, setoran ke pemilik. Tanpa ini, setiap pengeluaran
/// semacam itu muncul sebagai selisih kurang saat tutup shift.
/// </summary>
[ApiController]
[Authorize]
[Route("api/kas")]
public class KasController : ControllerBase
{
    private static readonly string[] Kategori =
        { "Operasional", "Kasbon", "Setoran", "Modal", "Lainnya" };

    private readonly GrosiraDbContext _db;
    private readonly LayananShift _shift;
    private readonly LayananPenomoran _nomor;

    public KasController(GrosiraDbContext db, LayananShift shift, LayananPenomoran nomor)
        => (_db, _shift, _nomor) = (db, shift, nomor);

    [HttpGet("kategori")]
    public ActionResult<List<string>> DaftarKategori() => Ok(Kategori.ToList());

    [HttpPost]
    public async Task<ActionResult<KasMutasiDto>> Catat(CatatKasRequest req, CancellationToken ct)
    {
        if (req.Jenis is not ("Masuk" or "Keluar"))
            return BadRequest(new { pesan = "Jenis mutasi harus 'Masuk' atau 'Keluar'." });
        if (!Kategori.Contains(req.Kategori))
            return BadRequest(new { pesan = $"Kategori harus salah satu dari: {string.Join(", ", Kategori)}." });
        if (req.Jumlah <= 0)
            return BadRequest(new { pesan = "Jumlah harus lebih besar dari nol." });
        if (string.IsNullOrWhiteSpace(req.Keterangan))
            return BadRequest(new { pesan = "Keterangan wajib diisi — ini satu-satunya penjelas ke mana uang itu pergi." });

        var penggunaId = PenggunaSaatIni.Id(User);

        // Menempel ke shift yang sedang terbuka, sama seperti nota. Bila belum ada
        // shift, mutasi tetap tercatat dan nanti ikut terhitung lewat rentang waktu.
        var shift = await _shift.AktifAsync(penggunaId, ct);

        var mutasi = new KasMutasi
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("KM", ct),
            CabangId = PenggunaSaatIni.CabangId(User),
            ShiftId = shift?.Id,
            Waktu = DateTimeOffset.UtcNow,
            Jenis = req.Jenis,
            Kategori = req.Kategori,
            Jumlah = req.Jumlah,
            Keterangan = req.Keterangan.Trim(),
            DicatatOleh = penggunaId,
            DibuatPada = DateTimeOffset.UtcNow
        };

        _db.KasMutasi.Add(mutasi);
        await _db.SaveChangesAsync(ct);

        var nama = await _db.Pengguna.Where(p => p.Id == penggunaId).Select(p => p.Nama).FirstAsync(ct);
        return Ok(KeDto(mutasi, nama));
    }

    /// <summary>
    /// Mutasi kas. Tanpa saringan, yang tampil adalah mutasi shift yang sedang
    /// terbuka — itu yang dibutuhkan kasir saat menutup laci.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<KasMutasiDto>>> Daftar(
        [FromQuery] Guid? shiftId, [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        [FromQuery] int batas = 100, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var q = _db.KasMutasi.AsNoTracking().Include(m => m.Pencatat)
            .Where(m => m.CabangId == cabangId);

        if (shiftId is not null) q = q.Where(m => m.ShiftId == shiftId);
        if (dari is not null) q = q.Where(m => m.Waktu >= KeUtc(dari.Value));
        if (sampai is not null) q = q.Where(m => m.Waktu < KeUtc(sampai.Value.AddDays(1)));

        var data = await q.OrderByDescending(m => m.Waktu)
            .Take(Math.Clamp(batas, 1, 500)).ToListAsync(ct);

        return Ok(data.Select(m => KeDto(m, m.Pencatat?.Nama ?? "-")).ToList());
    }

    private static KasMutasiDto KeDto(KasMutasi m, string pencatat) => new(
        m.Id, m.Nomor, m.Waktu, m.Jenis, m.Kategori, m.Jumlah, m.Keterangan,
        pencatat, m.ShiftId is not null);

    private static DateTime KeUtc(DateOnly tanggal)
        => DateTime.SpecifyKind(tanggal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
}
