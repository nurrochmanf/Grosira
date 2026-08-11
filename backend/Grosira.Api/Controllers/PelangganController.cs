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
[Route("api/pelanggan")]
public class PelangganController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public PelangganController(GrosiraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PelangganDto>>> Daftar(
        [FromQuery] string? q, [FromQuery] bool termasukNonaktif = false, CancellationToken ct = default)
    {
        var query = _db.Pelanggan.AsNoTracking().Include(p => p.LevelHarga)
            .Where(p => termasukNonaktif || p.Aktif);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var k = q.Trim().ToLower();
            query = query.Where(p => p.Nama.ToLower().Contains(k) || p.Kode.ToLower().Contains(k));
        }

        var pelanggan = await query.OrderBy(p => p.Nama).Take(200).ToListAsync(ct);
        var ids = pelanggan.Select(p => p.Id).ToList();

        var piutang = await _db.Piutang
            .Where(p => ids.Contains(p.PelangganId) && p.Status == "Terbuka")
            .GroupBy(p => p.PelangganId)
            .Select(g => new { g.Key, Sisa = g.Sum(x => x.Jumlah - x.Terbayar) })
            .ToDictionaryAsync(x => x.Key, x => x.Sisa, ct);

        return Ok(pelanggan.Select(p =>
        {
            var sisa = piutang.GetValueOrDefault(p.Id);
            return new PelangganDto(p.Id, p.Kode, p.Nama, p.Telepon, p.Alamat, p.LevelHarga?.Nama,
                p.LevelHargaId, p.LimitKredit, p.TempoHari, sisa,
                p.LimitKredit > 0 ? p.LimitKredit - sisa : 0, p.Aktif);
        }).ToList());
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Kasir")]
    public async Task<ActionResult<PelangganDto>> Simpan(SimpanPelangganRequest req, CancellationToken ct)
    {
        if (await _db.Pelanggan.AnyAsync(p => p.Kode == req.Kode, ct))
            return Conflict(new { pesan = $"Kode {req.Kode} sudah dipakai pelanggan lain." });

        var p = new Pelanggan
        {
            Id = Guid.NewGuid(), Kode = req.Kode, Nama = req.Nama, Telepon = req.Telepon,
            Alamat = req.Alamat, LevelHargaId = req.LevelHargaId, LimitKredit = req.LimitKredit,
            TempoHari = req.TempoHari, DibuatPada = DateTimeOffset.UtcNow
        };
        _db.Pelanggan.Add(p);
        await _db.SaveChangesAsync(ct);

        var level = await _db.LevelHarga.Where(l => l.Id == req.LevelHargaId).Select(l => l.Nama).FirstOrDefaultAsync(ct);
        return Ok(new PelangganDto(p.Id, p.Kode, p.Nama, p.Telepon, p.Alamat, level, p.LevelHargaId,
            p.LimitKredit, p.TempoHari, 0, p.LimitKredit, p.Aktif));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin,Kasir")]
    public async Task<ActionResult<PelangganDto>> Ubah(Guid id, SimpanPelangganRequest req, CancellationToken ct)
    {
        var p = await _db.Pelanggan.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return NotFound();

        p.Kode = req.Kode; p.Nama = req.Nama; p.Telepon = req.Telepon; p.Alamat = req.Alamat;
        p.LevelHargaId = req.LevelHargaId; p.LimitKredit = req.LimitKredit;
        p.TempoHari = req.TempoHari; p.Aktif = req.Aktif;
        await _db.SaveChangesAsync(ct);

        var level = await _db.LevelHarga.Where(l => l.Id == req.LevelHargaId).Select(l => l.Nama).FirstOrDefaultAsync(ct);
        var sisa = await _db.Piutang.Where(x => x.PelangganId == p.Id && x.Status == "Terbuka")
            .SumAsync(x => (decimal?)(x.Jumlah - x.Terbayar), ct) ?? 0;

        return Ok(new PelangganDto(p.Id, p.Kode, p.Nama, p.Telepon, p.Alamat, level, p.LevelHargaId,
            p.LimitKredit, p.TempoHari, sisa, p.LimitKredit > 0 ? p.LimitKredit - sisa : 0, p.Aktif));
    }

    [HttpGet("level-harga")]
    public async Task<ActionResult> LevelHarga(CancellationToken ct)
        => Ok(await _db.LevelHarga.AsNoTracking().OrderBy(l => l.Urutan)
            .Select(l => new { l.Id, l.Nama }).ToListAsync(ct));
}

[ApiController]
[Authorize]
[Route("api/piutang")]
public class PiutangController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public PiutangController(GrosiraDbContext db) => _db = db;

    /// <summary>Laporan umur piutang — jawaban atas "siapa yang harus ditagih hari ini".</summary>
    [HttpGet]
    public async Task<ActionResult<List<PiutangDto>>> Daftar(
        [FromQuery] Guid? pelangganId, [FromQuery] bool hanyaLewatTempo = false, CancellationToken ct = default)
    {
        var hariIni = DateOnly.FromDateTime(DateTime.Today);

        var q = _db.Piutang.AsNoTracking()
            .Include(p => p.Pelanggan).Include(p => p.Penjualan)
            .Where(p => p.Status == "Terbuka" && p.Jumlah > p.Terbayar);

        if (pelangganId is not null) q = q.Where(p => p.PelangganId == pelangganId);
        if (hanyaLewatTempo) q = q.Where(p => p.JatuhTempo < hariIni);

        var data = await q.OrderBy(p => p.JatuhTempo).Take(500).ToListAsync(ct);

        return Ok(data.Select(p =>
        {
            var hariLewat = hariIni.DayNumber - p.JatuhTempo.DayNumber;
            return new PiutangDto(p.Id, p.Pelanggan?.Nama ?? "-", p.Pelanggan?.Telepon,
                p.Penjualan?.Nomor ?? "-", p.Tanggal, p.JatuhTempo, p.Jumlah, p.Terbayar,
                p.Jumlah - p.Terbayar, hariLewat, Ember(hariLewat));
        }).ToList());
    }

    [HttpGet("ringkasan")]
    public async Task<ActionResult<List<RingkasanUmurPiutang>>> Ringkasan(CancellationToken ct)
    {
        var hariIni = DateOnly.FromDateTime(DateTime.Today);
        var data = await _db.Piutang.AsNoTracking()
            .Where(p => p.Status == "Terbuka" && p.Jumlah > p.Terbayar)
            .Select(p => new { p.JatuhTempo, Sisa = p.Jumlah - p.Terbayar })
            .ToListAsync(ct);

        var urutan = new[] { "Belum jatuh tempo", "1-30 hari", "31-60 hari", "61-90 hari", ">90 hari" };

        var hasil = data
            .GroupBy(p => Ember(hariIni.DayNumber - p.JatuhTempo.DayNumber))
            .Select(g => new RingkasanUmurPiutang(g.Key, g.Count(), g.Sum(x => x.Sisa)))
            .OrderBy(x => Array.IndexOf(urutan, x.Ember))
            .ToList();

        return Ok(hasil);
    }

    [HttpPost("{id:guid}/bayar")]
    public async Task<ActionResult> Bayar(Guid id, BayarPiutangRequest req, CancellationToken ct)
    {
        var piutang = await _db.Piutang.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (piutang is null) return NotFound();

        var sisa = piutang.Jumlah - piutang.Terbayar;
        if (req.Jumlah <= 0) return BadRequest(new { pesan = "Jumlah pembayaran harus lebih besar dari nol." });
        if (req.Jumlah > sisa)
            return BadRequest(new { pesan = $"Pembayaran melebihi sisa piutang Rp {sisa:N0}." });

        piutang.Terbayar += req.Jumlah;
        if (piutang.Terbayar >= piutang.Jumlah) piutang.Status = "Lunas";

        _db.PiutangPembayaran.Add(new PiutangPembayaran
        {
            Id = Guid.NewGuid(), PiutangId = piutang.Id, Tanggal = DateOnly.FromDateTime(DateTime.Today),
            Jumlah = req.Jumlah, Metode = req.Metode, Catatan = req.Catatan,
            DicatatOleh = PenggunaSaatIni.Id(User), DibuatPada = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return Ok(new { piutang.Status, sisa = piutang.Jumlah - piutang.Terbayar });
    }

    /// <summary>Menyusun teks pengingat tagihan yang siap dikirim lewat WhatsApp.</summary>
    [HttpGet("{id:guid}/pesan-pengingat")]
    public async Task<ActionResult> PesanPengingat(Guid id, CancellationToken ct)
    {
        var p = await _db.Piutang.AsNoTracking().Include(x => x.Pelanggan).Include(x => x.Penjualan)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return NotFound();

        var sisa = p.Jumlah - p.Terbayar;
        var teks = $"Halo {p.Pelanggan?.Nama}, mengingatkan tagihan nota {p.Penjualan?.Nomor} " +
                   $"sebesar Rp {sisa:N0} dengan jatuh tempo {p.JatuhTempo:dd MMM yyyy}. " +
                   $"Terima kasih.";

        var nomor = (p.Pelanggan?.Telepon ?? "").TrimStart('+');
        if (nomor.StartsWith("0")) nomor = "62" + nomor[1..];

        return Ok(new { teks, nomor, tautan = $"https://wa.me/{nomor}?text={Uri.EscapeDataString(teks)}" });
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
