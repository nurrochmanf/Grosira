using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Grosira.Api.Domain;
using Microsoft.IdentityModel.Tokens;

namespace Grosira.Api.Auth;

public class LayananToken
{
    private readonly IConfiguration _cfg;
    public LayananToken(IConfiguration cfg) => _cfg = cfg;

    public (string token, DateTimeOffset kedaluwarsa) Buat(Pengguna pengguna)
    {
        var kunci = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Key"]!));
        var kredensial = new SigningCredentials(kunci, SecurityAlgorithms.HmacSha256);
        var jam = int.TryParse(_cfg["Jwt:ExpiresHours"], out var h) ? h : 12;
        var kedaluwarsa = DateTimeOffset.UtcNow.AddHours(jam);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, pengguna.Id.ToString()),
            new(ClaimTypes.Name, pengguna.Nama),
            new(ClaimTypes.Role, pengguna.Peran),
            new("username", pengguna.Username),
            new("cabang_id", pengguna.CabangId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _cfg["Jwt:Issuer"],
            audience: _cfg["Jwt:Audience"],
            claims: claims,
            expires: kedaluwarsa.UtcDateTime,
            signingCredentials: kredensial);

        return (new JwtSecurityTokenHandler().WriteToken(token), kedaluwarsa);
    }
}

public static class PenggunaSaatIni
{
    public static Guid Id(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Guid CabangId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue("cabang_id")!);

    public static string Peran(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role) ?? "Kasir";
}
