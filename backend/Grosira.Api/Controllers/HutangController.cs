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
[Route("api/hutang")]
public class HutangController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public HutangController(GrosiraDbContext db) => _db = db;

    /// <summary>Umur hutang dagang — jawaban atas "siapa yang harus dibayar minggu ini".</summary>
    [HttpGet]
    public async Task<ActionResult<List<HutangDto>>> Daftar(
        [FromQuery] Guid? pemasokId, [FromQuery] bool hanyaLewatTempo = false, CancellationToken ct = default)
    {
        var hariIni = DateOnly.FromDateTime(DateTime.Today);

        var q = _db.Hutang.AsNoTracking()
            .Include(h => h.Pemasok).Include(h => h.Pembelian)
            .Where(h => h.Status == "Terbuka" && h.Jumlah > h.Terbayar);

        if (pemasokId is not null) q = q.Where(h => h.PemasokId == pemasokId);
        if (hanyaLewatTempo) q = q.Where(h => h.JatuhTempo < hariIni);

        var data = await q.OrderBy(h => h.JatuhTempo).Take(500).ToListAsync(ct);

        return Ok(data.Select(h =>
        {
            var hariLewat = hariIni.DayNumber - h.JatuhTempo.DayNumber;
            return new HutangDto(h.Id, h.Pemasok?.Nama ?? "-", h.Pemasok?.Telepon,
                h.Pembelian?.Nomor ?? "-", h.Tanggal, h.JatuhTempo, h.Jumlah, h.Terbayar,
                h.Jumlah - h.Terbayar, hariLewat, Ember(hariLewat));
        }).ToList());
    }

    [HttpGet("ringkasan")]
    public async Task<ActionResult<List<RingkasanUmurHutang>>> Ringkasan(CancellationToken ct)
    {
        var hariIni = DateOnly.FromDateTime(DateTime.Today);
        var data = await _db.Hutang.AsNoTracking()
            .Where(h => h.Status == "Terbuka" && h.Jumlah > h.Terbayar)
            .Select(h => new { h.JatuhTempo, Sisa = h.Jumlah - h.Terbayar })
            .ToListAsync(ct);

        var urutan = new[] { "Belum jatuh tempo", "1-30 hari", "31-60 hari", "61-90 hari", ">90 hari" };

        var hasil = data
            .GroupBy(h => Ember(hariIni.DayNumber - h.JatuhTempo.DayNumber))
            .Select(g => new RingkasanUmurHutang(g.Key, g.Count(), g.Sum(x => x.Sisa)))
            .OrderBy(x => Array.IndexOf(urutan, x.Ember))
            .ToList();

        return Ok(hasil);
    }

    [HttpPost("{id:guid}/bayar")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult> Bayar(Guid id, BayarHutangRequest req, CancellationToken ct)
    {
        var hutang = await _db.Hutang.FirstOrDefaultAsync(h => h.Id == id, ct);
        if (hutang is null) return NotFound();

        var sisa = hutang.Jumlah - hutang.Terbayar;
        if (req.Jumlah <= 0) return BadRequest(new { pesan = "Jumlah pembayaran harus lebih besar dari nol." });
        if (req.Jumlah > sisa)
            return BadRequest(new { pesan = $"Pembayaran melebihi sisa hutang Rp {sisa:N0}." });

        hutang.Terbayar += req.Jumlah;
        if (hutang.Terbayar >= hutang.Jumlah) hutang.Status = "Lunas";

        // Kolom terbayar pada pesanan pembelian ikut disamakan agar tidak ada
        // dua versi kebenaran saat data dibaca langsung lewat SQL.
        var pembelian = await _db.Pembelian.FirstOrDefaultAsync(p => p.Id == hutang.PembelianId, ct);
        if (pembelian is not null) pembelian.Terbayar = hutang.Terbayar;

        _db.HutangPembayaran.Add(new HutangPembayaran
        {
            Id = Guid.NewGuid(), HutangId = hutang.Id, Tanggal = DateOnly.FromDateTime(DateTime.Today),
            Jumlah = req.Jumlah, Metode = req.Metode, Catatan = req.Catatan,
            DicatatOleh = PenggunaSaatIni.Id(User), DibuatPada = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return Ok(new { hutang.Status, sisa = hutang.Jumlah - hutang.Terbayar });
    }

    private static string Ember(int hariLewat) => hariLewat switch
    {
        <= 0 => "Belum jatuh tempo",
        <= 30 => "1-30 hari",
        <= 60 => "31-60 hari",
        <= 90 => "61-90 hari",
        _ => ">90 hari"
    };
}
