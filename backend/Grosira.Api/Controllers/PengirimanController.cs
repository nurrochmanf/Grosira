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
[Route("api/pengiriman")]
public class PengirimanController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananPengiriman _kirim;

    public PengirimanController(GrosiraDbContext db, LayananPengiriman kirim)
        => (_db, _kirim) = (db, kirim);

    [HttpGet]
    public async Task<ActionResult<List<PengirimanDto>>> Daftar(
        [FromQuery] string? status, [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var cabang = await NamaCabangAsync(cabangId, ct);

        var q = _db.Pengiriman.AsNoTracking()
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Penjualan).ThenInclude(n => n!.Pelanggan)
            .Where(p => p.CabangId == cabangId);

        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(p => p.Status == status);
        if (dari is not null) q = q.Where(p => p.Tanggal >= dari);
        if (sampai is not null) q = q.Where(p => p.Tanggal <= sampai);

        var data = await q.OrderByDescending(p => p.Tanggal).ThenByDescending(p => p.DibuatPada)
            .Take(200).ToListAsync(ct);

        return Ok(data.Select(p => LayananPengiriman.KeDto(p, cabang)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PengirimanDto>> Detail(Guid id, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        try
        {
            var hasil = await _kirim.AmbilAsync(id, cabangId, ct);
            return Ok(LayananPengiriman.KeDto(hasil, await NamaCabangAsync(cabangId, ct)));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { pesan = ex.Message });
        }
    }

    /// <summary>Isi nota beserta sisa yang belum pernah dibuatkan surat jalan.</summary>
    [HttpGet("sumber/{penjualanId:guid}")]
    public async Task<ActionResult<SumberPengirimanDto>> Sumber(Guid penjualanId, CancellationToken ct)
    {
        try
        {
            return Ok(await _kirim.SumberAsync(penjualanId, PenggunaSaatIni.CabangId(User), ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>
    /// Nota yang barangnya belum seluruhnya diantar — daftar kerja harian
    /// bagian pengiriman. Hanya nota atas nama pelanggan: pembeli yang datang
    /// sendiri ke toko membawa barangnya pulang, tidak perlu surat jalan.
    /// </summary>
    [HttpGet("belum-kirim")]
    public async Task<ActionResult<List<NotaBelumKirimDto>>> BelumKirim(
        [FromQuery] int hari = 30, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var batas = DateTimeOffset.UtcNow.AddDays(-Math.Clamp(hari, 1, 365));

        var nota = await _db.Penjualan.AsNoTracking()
            .Include(p => p.Baris).Include(p => p.Pelanggan)
            .Where(p => p.CabangId == cabangId && p.Status != "Batal"
                        && p.PelangganId != null && p.Waktu >= batas)
            .OrderByDescending(p => p.Waktu)
            .Take(300)
            .ToListAsync(ct);

        var ids = nota.Select(n => n.Id).ToList();

        var terkirim = await _db.PengirimanBaris.AsNoTracking()
            .Where(pb => _db.Pengiriman.Any(p => p.Id == pb.PengirimanId
                                                 && ids.Contains(p.PenjualanId)
                                                 && p.Status != "Batal"))
            .GroupBy(pb => pb.PenjualanBarisId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

        var hasil = nota.Select(n =>
        {
            var sisa = n.Baris.Sum(b => Math.Max(0, b.Qty - (terkirim.TryGetValue(b.Id, out var q) ? q : 0)));
            return new NotaBelumKirimDto(n.Id, n.Nomor, n.Waktu, n.Pelanggan?.Nama,
                n.Pelanggan?.Alamat, n.Total, sisa);
        }).Where(x => x.SisaBarisBelumKirim > 0).ToList();

        return Ok(hasil);
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang,Kasir")]
    public async Task<ActionResult<PengirimanDto>> Buat(BuatPengirimanRequest req, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        try
        {
            var hasil = await _kirim.BuatAsync(req, cabangId, PenggunaSaatIni.Id(User), ct);
            return Ok(LayananPengiriman.KeDto(hasil, await NamaCabangAsync(cabangId, ct)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>Menggerakkan surat jalan satu langkah: Disiapkan → Dikirim → Diterima.</summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Roles = "Pemilik,Admin,Gudang,Kasir")]
    public async Task<ActionResult<PengirimanDto>> UbahStatus(Guid id,
        UbahStatusPengirimanRequest req, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        try
        {
            var hasil = await _kirim.UbahStatusAsync(id, req, cabangId, ct);
            return Ok(LayananPengiriman.KeDto(hasil, await NamaCabangAsync(cabangId, ct)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpPost("{id:guid}/batal")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PengirimanDto>> Batalkan(Guid id,
        BatalkanPengirimanRequest req, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        try
        {
            var hasil = await _kirim.BatalkanAsync(id, cabangId, PenggunaSaatIni.Id(User), req.Alasan, ct);
            return Ok(LayananPengiriman.KeDto(hasil, await NamaCabangAsync(cabangId, ct)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    private async Task<string> NamaCabangAsync(Guid cabangId, CancellationToken ct)
        => await _db.Cabang.AsNoTracking().Where(c => c.Id == cabangId)
            .Select(c => c.Nama).FirstOrDefaultAsync(ct) ?? "GROSIRA";
}
