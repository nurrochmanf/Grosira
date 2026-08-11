using Grosira.Api.Data;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cabang")]
public class CabangController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public CabangController(GrosiraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CabangRingkasDto>>> Daftar(CancellationToken ct)
        => Ok(await _db.Cabang.AsNoTracking().Where(c => c.Aktif).OrderBy(c => c.Nama)
            .Select(c => new CabangRingkasDto(c.Id, c.Kode, c.Nama)).ToListAsync(ct));
}
