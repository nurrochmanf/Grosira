using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pemasok")]
public class PemasokController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public PemasokController(GrosiraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PemasokDto>>> Daftar(
        [FromQuery] string? q, [FromQuery] bool termasukNonaktif = false, CancellationToken ct = default)
    {
        var query = _db.Pemasok.AsNoTracking().Where(p => termasukNonaktif || p.Aktif);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var k = q.Trim().ToLower();
            query = query.Where(p => p.Nama.ToLower().Contains(k) || p.Kode.ToLower().Contains(k));
        }

        var data = await query.OrderBy(p => p.Nama).Take(200).ToListAsync(ct);
        return Ok(data.Select(KeDto).ToList());
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PemasokDto>> Simpan(SimpanPemasokRequest req, CancellationToken ct)
    {
        if (await _db.Pemasok.AnyAsync(p => p.Kode == req.Kode, ct))
            return Conflict(new { pesan = $"Kode {req.Kode} sudah dipakai pemasok lain." });

        var pemasok = new Pemasok
        {
            Id = Guid.NewGuid(), Kode = req.Kode, Nama = req.Nama, Telepon = req.Telepon,
            Alamat = req.Alamat, TempoHari = req.TempoHari, Aktif = req.Aktif
        };
        _db.Pemasok.Add(pemasok);
        await _db.SaveChangesAsync(ct);

        return Ok(KeDto(pemasok));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PemasokDto>> Ubah(Guid id, SimpanPemasokRequest req, CancellationToken ct)
    {
        var pemasok = await _db.Pemasok.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pemasok is null) return NotFound();

        pemasok.Kode = req.Kode; pemasok.Nama = req.Nama; pemasok.Telepon = req.Telepon;
        pemasok.Alamat = req.Alamat; pemasok.TempoHari = req.TempoHari; pemasok.Aktif = req.Aktif;
        await _db.SaveChangesAsync(ct);

        return Ok(KeDto(pemasok));
    }

    private static PemasokDto KeDto(Pemasok p) =>
        new(p.Id, p.Kode, p.Nama, p.Telepon, p.Alamat, p.TempoHari, p.Aktif);
}
