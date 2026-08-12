using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Dtos;
using Grosira.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/shift")]
public class ShiftController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananShift _shift;

    public ShiftController(GrosiraDbContext db, LayananShift shift) => (_db, _shift) = (db, shift);

    /// <summary>Shift yang sedang dipegang pengguna ini, beserta hitungan kas sementara.</summary>
    [HttpGet("aktif")]
    public async Task<ActionResult<RingkasanShiftDto?>> Aktif(CancellationToken ct)
    {
        var shift = await _shift.AktifAsync(PenggunaSaatIni.Id(User), ct);
        return shift is null ? Ok(null) : Ok(await _shift.KeDtoAsync(shift, ct));
    }

    [HttpPost("buka")]
    public async Task<ActionResult<RingkasanShiftDto>> Buka(BukaShiftRequest req, CancellationToken ct)
    {
        var shift = await _shift.BukaAsync(PenggunaSaatIni.CabangId(User), PenggunaSaatIni.Id(User), req, ct);
        return Ok(await _shift.KeDtoAsync(shift, ct));
    }

    /// <summary>
    /// Menutup shift. Hanya pemiliknya sendiri yang boleh menutup, kecuali
    /// Pemilik atau Admin yang memang bertugas menerima serah terima.
    /// </summary>
    [HttpPost("{id:guid}/tutup")]
    public async Task<ActionResult<RingkasanShiftDto>> Tutup(Guid id, TutupShiftRequest req, CancellationToken ct)
    {
        var shift = await _db.ShiftKasir.Include(s => s.Pengguna).FirstOrDefaultAsync(s => s.Id == id, ct);
        if (shift is null) return NotFound();

        var peran = PenggunaSaatIni.Peran(User);
        if (shift.PenggunaId != PenggunaSaatIni.Id(User) && peran is not ("Pemilik" or "Admin"))
            return Forbid();

        await _shift.TutupAsync(shift, PenggunaSaatIni.Id(User), req, ct);
        return Ok(await _shift.KeDtoAsync(shift, ct));
    }

    /// <summary>
    /// Riwayat shift. Kasir hanya melihat shiftnya sendiri; Pemilik dan Admin
    /// melihat seluruh kasir di cabangnya.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<RingkasanShiftDto>>> Daftar(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai, [FromQuery] Guid? penggunaId,
        [FromQuery] int batas = 50, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var peran = PenggunaSaatIni.Peran(User);

        var q = _db.ShiftKasir.Include(s => s.Pengguna).Where(s => s.CabangId == cabangId);

        if (peran is not ("Pemilik" or "Admin"))
            q = q.Where(s => s.PenggunaId == PenggunaSaatIni.Id(User));
        else if (penggunaId is not null)
            q = q.Where(s => s.PenggunaId == penggunaId);

        if (dari is not null) q = q.Where(s => s.DibukaPada >= KeUtc(dari.Value));
        if (sampai is not null) q = q.Where(s => s.DibukaPada < KeUtc(sampai.Value.AddDays(1)));

        var data = await q.OrderByDescending(s => s.DibukaPada)
            .Take(Math.Clamp(batas, 1, 200)).ToListAsync(ct);

        var hasil = new List<RingkasanShiftDto>(data.Count);
        foreach (var s in data) hasil.Add(await _shift.KeDtoAsync(s, ct));
        return Ok(hasil);
    }

    private static DateTime KeUtc(DateOnly tanggal)
        => DateTime.SpecifyKind(tanggal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
}
