using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/gudang")]
public class GudangController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public GudangController(GrosiraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<GudangDto>>> Daftar(
        [FromQuery] string? q, [FromQuery] bool termasukNonaktif = false, CancellationToken ct = default)
    {
        var query = _db.Gudang.AsNoTracking().Include(g => g.Cabang)
            .Where(g => termasukNonaktif || g.Aktif);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var k = q.Trim().ToLower();
            query = query.Where(g => g.Nama.ToLower().Contains(k) || g.Kode.ToLower().Contains(k));
        }

        var data = await query.OrderBy(g => g.Nama).Take(200).ToListAsync(ct);
        return Ok(data.Select(KeDto).ToList());
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<GudangDto>> Simpan(SimpanGudangRequest req, CancellationToken ct)
    {
        if (await _db.Gudang.AnyAsync(g => g.Kode == req.Kode, ct))
            return Conflict(new { pesan = $"Kode {req.Kode} sudah dipakai gudang lain." });

        var cabang = await _db.Cabang.FirstOrDefaultAsync(c => c.Id == req.CabangId, ct);
        if (cabang is null) return BadRequest(new { pesan = "Cabang tidak ditemukan." });

        var gudang = new Gudang
        {
            Id = Guid.NewGuid(), Kode = req.Kode, Nama = req.Nama, Alamat = req.Alamat,
            CabangId = req.CabangId, Aktif = req.Aktif, DibuatPada = DateTimeOffset.UtcNow
        };
        _db.Gudang.Add(gudang);
        await _db.SaveChangesAsync(ct);

        return Ok(new GudangDto(gudang.Id, gudang.Kode, gudang.Nama, gudang.Alamat,
            gudang.CabangId, cabang.Nama, gudang.Aktif));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<GudangDto>> Ubah(Guid id, SimpanGudangRequest req, CancellationToken ct)
    {
        var gudang = await _db.Gudang.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (gudang is null) return NotFound();

        var cabang = await _db.Cabang.FirstOrDefaultAsync(c => c.Id == req.CabangId, ct);
        if (cabang is null) return BadRequest(new { pesan = "Cabang tidak ditemukan." });

        gudang.Kode = req.Kode; gudang.Nama = req.Nama; gudang.Alamat = req.Alamat;
        gudang.CabangId = req.CabangId; gudang.Aktif = req.Aktif;
        await _db.SaveChangesAsync(ct);

        return Ok(new GudangDto(gudang.Id, gudang.Kode, gudang.Nama, gudang.Alamat,
            gudang.CabangId, cabang.Nama, gudang.Aktif));
    }

    private static GudangDto KeDto(Gudang g) => new(
        g.Id, g.Kode, g.Nama, g.Alamat, g.CabangId, g.Cabang?.Nama ?? "-", g.Aktif);
}
