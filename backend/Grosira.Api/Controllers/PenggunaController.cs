using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pengguna")]
public class PenggunaController : ControllerBase
{
    private static readonly string[] Peran = { "Pemilik", "Admin", "Gudang", "Kasir" };
    private const int PanjangSandiMinimum = 8;

    private readonly GrosiraDbContext _db;
    public PenggunaController(GrosiraDbContext db) => _db = db;

    /// <summary>
    /// Daftar pengguna di cabang sendiri, sebatas nama dan peran. Dibiarkan
    /// terbuka untuk semua peran karena dipakai mengisi saringan kasir di laporan;
    /// tidak ada data sensitif yang keluar dari sini.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PenggunaRingkasDto>>> Daftar(
        [FromQuery] bool termasukNonaktif = false, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);

        var q = _db.Pengguna.AsNoTracking().Where(p => p.CabangId == cabangId);
        if (!termasukNonaktif) q = q.Where(p => p.Aktif);

        var data = await q.OrderBy(p => p.Nama)
            .Select(p => new PenggunaRingkasDto(p.Id, p.Nama, p.Peran, p.Aktif))
            .ToListAsync(ct);

        return Ok(data);
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<PenggunaRingkasDto>> Tambah(BuatPenggunaRequest req, CancellationToken ct)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var nama = (req.Nama ?? "").Trim();

        if (nama.Length == 0) return BadRequest(new { pesan = "Nama wajib diisi." });
        if (username.Length < 3)
            return BadRequest(new { pesan = "Nama pengguna minimal 3 huruf." });
        if (!Peran.Contains(req.Peran))
            return BadRequest(new { pesan = $"Peran harus salah satu dari: {string.Join(", ", Peran)}." });
        if ((req.KataSandi ?? "").Length < PanjangSandiMinimum)
            return BadRequest(new { pesan = $"Sandi minimal {PanjangSandiMinimum} karakter." });

        // Username unik untuk seluruh sistem, bukan per cabang, karena itulah
        // yang dipakai saat masuk.
        if (await _db.Pengguna.AnyAsync(p => p.Username == username, ct))
            return BadRequest(new { pesan = $"Nama pengguna \"{username}\" sudah dipakai." });

        var pengguna = new Pengguna
        {
            Id = Guid.NewGuid(),
            CabangId = PenggunaSaatIni.CabangId(User),
            Nama = nama,
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.KataSandi),
            Peran = req.Peran,
            Aktif = req.Aktif,
            DibuatPada = DateTimeOffset.UtcNow
        };

        _db.Pengguna.Add(pengguna);
        await _db.SaveChangesAsync(ct);

        return Ok(new PenggunaRingkasDto(pengguna.Id, pengguna.Nama, pengguna.Peran, pengguna.Aktif));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<PenggunaRingkasDto>> Ubah(Guid id, UbahPenggunaRequest req,
        CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var pengguna = await _db.Pengguna.FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct);
        if (pengguna is null) return NotFound();

        var nama = (req.Nama ?? "").Trim();
        if (nama.Length == 0) return BadRequest(new { pesan = "Nama wajib diisi." });
        if (!Peran.Contains(req.Peran))
            return BadRequest(new { pesan = $"Peran harus salah satu dari: {string.Join(", ", Peran)}." });

        // Menurunkan peran atau menonaktifkan diri sendiri bisa mengunci pemakainya
        // keluar dari aplikasinya sendiri.
        if (pengguna.Id == PenggunaSaatIni.Id(User) && (req.Peran != pengguna.Peran || !req.Aktif))
            return BadRequest(new { pesan = "Peran dan status akun sendiri tidak bisa diubah dari sini." });

        if (await MenghabiskanPemilikAsync(pengguna, req.Peran, req.Aktif, ct))
            return BadRequest(new { pesan = "Harus tersisa minimal satu Pemilik yang aktif di cabang ini." });

        pengguna.Nama = nama;
        pengguna.Peran = req.Peran;
        pengguna.Aktif = req.Aktif;
        await _db.SaveChangesAsync(ct);

        return Ok(new PenggunaRingkasDto(pengguna.Id, pengguna.Nama, pengguna.Peran, pengguna.Aktif));
    }

    /// <summary>
    /// Mengganti sandi. Pengguna tidak dihapus melainkan dinonaktifkan, sehingga
    /// nota lama tetap menunjuk ke nama kasir yang benar.
    /// </summary>
    [HttpPost("{id:guid}/sandi")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult> GantiSandi(Guid id, GantiSandiRequest req, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var pengguna = await _db.Pengguna.FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct);
        if (pengguna is null) return NotFound();

        if ((req.KataSandiBaru ?? "").Length < PanjangSandiMinimum)
            return BadRequest(new { pesan = $"Sandi minimal {PanjangSandiMinimum} karakter." });

        pengguna.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.KataSandiBaru);
        await _db.SaveChangesAsync(ct);

        return Ok(new { pesan = $"Sandi {pengguna.Nama} sudah diganti." });
    }

    /// <summary>Benar bila perubahan ini menyisakan cabang tanpa Pemilik aktif.</summary>
    private async Task<bool> MenghabiskanPemilikAsync(Pengguna pengguna, string peranBaru, bool aktifBaru,
        CancellationToken ct)
    {
        if (pengguna.Peran != "Pemilik" || !pengguna.Aktif) return false;
        if (peranBaru == "Pemilik" && aktifBaru) return false;

        var pemilikLain = await _db.Pengguna.CountAsync(
            p => p.CabangId == pengguna.CabangId && p.Peran == "Pemilik" && p.Aktif && p.Id != pengguna.Id, ct);

        return pemilikLain == 0;
    }
}
