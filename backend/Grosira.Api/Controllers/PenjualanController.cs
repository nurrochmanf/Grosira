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
[Route("api/penjualan")]
public class PenjualanController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananPenjualan _penjualan;
    private readonly LayananHarga _harga;

    public PenjualanController(GrosiraDbContext db, LayananPenjualan penjualan, LayananHarga harga)
        => (_db, _penjualan, _harga) = (db, penjualan, harga);

    /// <summary>Dipanggil kasir setiap kali kuantitas atau pelanggan berubah.</summary>
    [HttpPost("cek-harga")]
    public async Task<ActionResult<CekHargaResponse>> CekHarga(CekHargaRequest req, CancellationToken ct)
    {
        var satuan = await _db.ProdukSatuan.AsNoTracking()
            .Where(s => s.ProdukId == req.ProdukId && s.Nama == req.SatuanNama)
            .Select(s => new { s.Id, s.Faktor }).FirstOrDefaultAsync(ct);

        var faktor = satuan?.Faktor ?? 1m;
        var qtyDasar = req.Qty * faktor;
        var hasil = await _harga.HitungAsync(req.ProdukId, qtyDasar, req.PelangganId, faktor,
            satuan?.Id, ct);

        return Ok(new CekHargaResponse(hasil.HargaSatuan, hasil.HargaDasar, qtyDasar,
            hasil.Sumber, hasil.KenaHargaMinimum));
    }

    [HttpPost]
    public async Task<ActionResult<PenjualanDto>> Buat(BuatPenjualanRequest req, CancellationToken ct)
    {
        try
        {
            var hasil = await _penjualan.BuatAsync(req,
                PenggunaSaatIni.CabangId(User), PenggunaSaatIni.Id(User), ct);
            return Ok(LayananPenjualan.KeDto(hasil));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>Mengirim antrean nota yang tersimpan di perangkat saat internet putus.</summary>
    [HttpPost("sinkron")]
    public async Task<ActionResult> Sinkron(List<BuatPenjualanRequest> antrean, CancellationToken ct)
    {
        var berhasil = new List<object>();
        var gagal = new List<object>();

        foreach (var req in antrean)
        {
            try
            {
                var hasil = await _penjualan.BuatAsync(req,
                    PenggunaSaatIni.CabangId(User), PenggunaSaatIni.Id(User), ct);
                berhasil.Add(new { req.IdempotencyKey, hasil.Nomor, hasil.Total });
            }
            catch (Exception ex)
            {
                gagal.Add(new { req.IdempotencyKey, pesan = ex.Message });
            }
        }

        return Ok(new { berhasil, gagal });
    }

    /// <summary>
    /// Membatalkan nota yang salah dicatat. Hanya Pemilik dan Admin — pembatalan
    /// menghapus penjualan dari seluruh laporan, jadi tidak boleh berada di tangan
    /// orang yang membuat notanya sendiri.
    /// </summary>
    [HttpPost("{id:guid}/batal")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<PenjualanDto>> Batalkan(Guid id, BatalkanPenjualanRequest req,
        CancellationToken ct)
    {
        try
        {
            var hasil = await _penjualan.BatalkanAsync(id, PenggunaSaatIni.CabangId(User),
                PenggunaSaatIni.Id(User), req.Alasan, ct);
            return Ok(LayananPenjualan.KeDto(hasil));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>
    /// Riwayat nota. Nota batal disembunyikan secara bawaan supaya pemakaian lain
    /// — misalnya memilih nota untuk diretur — tidak perlu menyaringnya sendiri.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PenjualanDto>>> Daftar(
        [FromQuery] DateOnly? dari, [FromQuery] DateOnly? sampai,
        [FromQuery] bool termasukBatal = false,
        [FromQuery] int batas = 50, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var q = _db.Penjualan.AsNoTracking()
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pelanggan).Include(p => p.Kasir)
            .Where(p => p.CabangId == cabangId && (termasukBatal || p.Status == "Selesai"));

        if (dari is not null)
        {
            var mulai = DateTime.SpecifyKind(dari.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
            q = q.Where(p => p.Waktu >= mulai);
        }
        if (sampai is not null)
        {
            var akhir = DateTime.SpecifyKind(sampai.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
            q = q.Where(p => p.Waktu < akhir);
        }

        var data = await q.OrderByDescending(p => p.Waktu).Take(Math.Clamp(batas, 1, 500)).ToListAsync(ct);
        return Ok(data.Select(LayananPenjualan.KeDto).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PenjualanDto>> Detail(Guid id, CancellationToken ct)
    {
        var p = await _db.Penjualan.AsNoTracking()
            .Include(x => x.Baris).ThenInclude(b => b.Produk)
            .Include(x => x.Pelanggan).Include(x => x.Kasir)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return p is null ? NotFound() : Ok(LayananPenjualan.KeDto(p));
    }
}
