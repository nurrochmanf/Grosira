using System.Security.Claims;
using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananToken _token;

    public AuthController(GrosiraDbContext db, LayananToken token) => (_db, _token) = (db, token);

    [HttpPost("masuk")]
    [AllowAnonymous]
    public async Task<ActionResult<MasukResponse>> Masuk(MasukRequest req, CancellationToken ct)
    {
        var pengguna = await _db.Pengguna.Include(p => p.Cabang)
            .FirstOrDefaultAsync(p => p.Username == req.Username && p.Aktif, ct);

        if (pengguna is null || !BCrypt.Net.BCrypt.Verify(req.Password, pengguna.PasswordHash))
            return Unauthorized(new { pesan = "Nama pengguna atau sandi tidak cocok." });

        var (token, kedaluwarsa) = _token.Buat(pengguna);
        return Ok(new MasukResponse(token, kedaluwarsa, new PenggunaDto(
            pengguna.Id, pengguna.Nama, pengguna.Username, pengguna.Peran,
            pengguna.CabangId, pengguna.Cabang?.Nama ?? "-")));
    }

    [HttpGet("saya")]
    [Authorize]
    public async Task<ActionResult<PenggunaDto>> Saya(CancellationToken ct)
    {
        var id = PenggunaSaatIni.Id(User);
        var p = await _db.Pengguna.Include(x => x.Cabang).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return NotFound();
        return Ok(new PenggunaDto(p.Id, p.Nama, p.Username, p.Peran, p.CabangId, p.Cabang?.Nama ?? "-"));
    }
}
