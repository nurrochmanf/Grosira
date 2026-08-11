using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/kategori")]
public class KategoriController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public KategoriController(GrosiraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<KategoriDto>>> Daftar(CancellationToken ct)
        => Ok(await _db.Kategori.AsNoTracking().OrderBy(k => k.Nama)
            .Select(k => new KategoriDto(k.Id, k.Nama)).ToListAsync(ct));

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<KategoriDto>> Simpan(SimpanKategoriRequest req, CancellationToken ct)
    {
        if (await _db.Kategori.AnyAsync(k => k.Nama == req.Nama, ct))
            return Conflict(new { pesan = $"Kategori {req.Nama} sudah ada." });

        var kategori = new Kategori { Id = Guid.NewGuid(), Nama = req.Nama };
        _db.Kategori.Add(kategori);
        await _db.SaveChangesAsync(ct);

        return Ok(new KategoriDto(kategori.Id, kategori.Nama));
    }
}
