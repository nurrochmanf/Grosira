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
[Route("api/retur")]
public class ReturController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananRetur _retur;

    public ReturController(GrosiraDbContext db, LayananRetur retur) => (_db, _retur) = (db, retur);

    // ------------------------------------------------------------
    // Retur penjualan
    // ------------------------------------------------------------
    /// <summary>Isi sebuah nota beserta sisa kuantitas yang masih boleh diretur.</summary>
    [HttpGet("penjualan/sumber/{penjualanId:guid}")]
    public async Task<ActionResult<SumberReturPenjualanDto>> SumberPenjualan(Guid penjualanId, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var p = await _db.Penjualan.AsNoTracking()
            .Include(x => x.Baris).ThenInclude(b => b.Produk).Include(x => x.Pelanggan)
            .FirstOrDefaultAsync(x => x.Id == penjualanId && x.CabangId == cabangId, ct);
        if (p is null) return NotFound();

        var sudah = await _retur.SudahDireturPenjualanAsync(p.Id, ct);

        var sisaPiutang = await _db.Piutang.AsNoTracking()
            .Where(x => x.PenjualanId == p.Id && x.Status != "Batal")
            .SumAsync(x => (decimal?)(x.Jumlah - x.Terbayar), ct) ?? 0;

        var baris = p.Baris.Select(b =>
        {
            var diretur = sudah.TryGetValue(b.Id, out var q) ? q : 0;
            return new BarisSumberReturDto(b.Id, b.ProdukId, b.Produk?.Nama ?? "-", b.SatuanNama,
                b.Qty, diretur, b.Qty - diretur, b.HargaSatuan);
        }).ToList();

        return Ok(new SumberReturPenjualanDto(p.Id, p.Nomor, p.Waktu, p.Pelanggan?.Nama,
            p.MetodeBayar, p.Total, sisaPiutang, baris));
    }

    [HttpPost("penjualan")]
    public async Task<ActionResult<ReturPenjualanDto>> BuatReturPenjualan(
        BuatReturPenjualanRequest req, CancellationToken ct)
    {
        try
        {
            var hasil = await _retur.ReturPenjualanAsync(req,
                PenggunaSaatIni.CabangId(User), PenggunaSaatIni.Id(User), ct);
            return Ok(LayananRetur.KeDto(hasil));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpGet("penjualan")]
    public async Task<ActionResult<List<ReturPenjualanDto>>> DaftarReturPenjualan(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        [FromQuery] int batas = 100, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var q = _db.ReturPenjualan.AsNoTracking()
            .Include(r => r.Penjualan).ThenInclude(p => p!.Pelanggan)
            .Include(r => r.Baris).ThenInclude(b => b.Produk)
            .Where(r => r.CabangId == cabangId);

        if (dari is not null) q = q.Where(r => r.Waktu >= KeUtc(dari.Value));
        if (sampai is not null) q = q.Where(r => r.Waktu < KeUtc(sampai.Value.AddDays(1)));

        var data = await q.OrderByDescending(r => r.Waktu).Take(Math.Clamp(batas, 1, 500)).ToListAsync(ct);
        return Ok(data.Select(LayananRetur.KeDto).ToList());
    }

    // ------------------------------------------------------------
    // Retur pembelian
    // ------------------------------------------------------------
    /// <summary>Isi sebuah pesanan pembelian beserta sisa yang masih boleh dikembalikan.</summary>
    [HttpGet("pembelian/sumber/{pembelianId:guid}")]
    public async Task<ActionResult<SumberReturPembelianDto>> SumberPembelian(Guid pembelianId, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var p = await _db.Pembelian.AsNoTracking()
            .Include(x => x.Baris).ThenInclude(b => b.Produk).Include(x => x.Pemasok)
            .FirstOrDefaultAsync(x => x.Id == pembelianId && x.CabangId == cabangId, ct);
        if (p is null) return NotFound();

        var sudah = await _retur.SudahDireturPembelianAsync(p.Id, ct);

        var sisaHutang = await _db.Hutang.AsNoTracking()
            .Where(h => h.PembelianId == p.Id && h.Status != "Batal")
            .SumAsync(h => (decimal?)(h.Jumlah - h.Terbayar), ct) ?? 0;

        // Yang bisa dikembalikan adalah yang sudah benar-benar tiba, bukan yang
        // dipesan. Pesanan yang datang separuh hanya menyisakan separuh itu
        // untuk diretur; sisanya belum pernah ada di gudang.
        var baris = p.Baris.Select(b =>
        {
            var diretur = sudah.TryGetValue(b.Id, out var q) ? q : 0;
            return new BarisSumberReturDto(b.Id, b.ProdukId, b.Produk?.Nama ?? "-", b.SatuanNama,
                b.QtyDiterima, diretur, Math.Max(0, b.QtyDiterima - diretur), b.HargaSatuan);
        }).ToList();

        return Ok(new SumberReturPembelianDto(p.Id, p.Nomor, p.Pemasok?.Nama ?? "-",
            p.Tanggal, p.Status, p.Total, sisaHutang, baris));
    }

    [HttpPost("pembelian")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<ReturPembelianDto>> BuatReturPembelian(
        BuatReturPembelianRequest req, CancellationToken ct)
    {
        try
        {
            var hasil = await _retur.ReturPembelianAsync(req,
                PenggunaSaatIni.CabangId(User), PenggunaSaatIni.Id(User), ct);
            return Ok(LayananRetur.KeDto(hasil));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpGet("pembelian")]
    public async Task<ActionResult<List<ReturPembelianDto>>> DaftarReturPembelian(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        [FromQuery] int batas = 100, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var q = _db.ReturPembelian.AsNoTracking()
            .Include(r => r.Pemasok).Include(r => r.Pembelian)
            .Include(r => r.Baris).ThenInclude(b => b.Produk)
            .Where(r => r.CabangId == cabangId);

        if (dari is not null) q = q.Where(r => r.Tanggal >= dari.Value);
        if (sampai is not null) q = q.Where(r => r.Tanggal <= sampai.Value);

        var data = await q.OrderByDescending(r => r.Tanggal).ThenByDescending(r => r.DibuatPada)
            .Take(Math.Clamp(batas, 1, 500)).ToListAsync(ct);
        return Ok(data.Select(LayananRetur.KeDto).ToList());
    }

    private static DateTime KeUtc(DateOnly tanggal)
        => DateTime.SpecifyKind(tanggal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
}
