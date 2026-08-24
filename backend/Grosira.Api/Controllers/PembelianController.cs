using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Grosira.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pembelian")]
public class PembelianController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananPembelian _pembelian;
    private readonly LayananPenomoran _nomor;

    public PembelianController(GrosiraDbContext db, LayananPembelian pembelian, LayananPenomoran nomor)
        => (_db, _pembelian, _nomor) = (db, pembelian, nomor);

    [HttpGet]
    public async Task<ActionResult<List<PembelianDto>>> Daftar(CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var data = await _db.Pembelian.AsNoTracking().Include(p => p.Pemasok)
            .Where(p => p.CabangId == cabangId)
            .OrderByDescending(p => p.Tanggal).ThenByDescending(p => p.DibuatPada)
            .Take(100).ToListAsync(ct);

        return Ok(data.Select(p => new PembelianDto(p.Id, p.Nomor, p.Pemasok?.Nama ?? "-",
            p.Tanggal, p.Status, p.Total, p.JatuhTempo)).ToList());
    }

    /// <summary>Isi pesanan beserta sisa yang belum datang dan riwayat penerimaannya.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PembelianDetailDto>> Detail(Guid id, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);

        var pembelian = await _db.Pembelian.AsNoTracking()
            .Include(p => p.Pemasok).Include(p => p.Baris).ThenInclude(b => b.Produk)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct);
        if (pembelian is null) return NotFound();

        var penerimaan = await _db.Penerimaan.AsNoTracking()
            .Include(p => p.Pembelian).ThenInclude(x => x!.Pemasok)
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Where(p => p.PembelianId == id)
            .OrderBy(p => p.Tanggal).ThenBy(p => p.DibuatPada)
            .ToListAsync(ct);

        var bisaDiubah = pembelian.Status != "Batal"
                         && penerimaan.Count == 0
                         && pembelian.Baris.All(b => b.QtyDiterima <= 0);

        return Ok(new PembelianDetailDto(
            pembelian.Id, pembelian.Nomor, pembelian.PemasokId, pembelian.Pemasok?.Nama ?? "-",
            pembelian.Tanggal, pembelian.Status, pembelian.Total, pembelian.JatuhTempo,
            pembelian.Catatan, pembelian.AlasanBatal, bisaDiubah,
            pembelian.Baris.Select(LayananPembelian.KeBarisDto).ToList(),
            penerimaan.Select(LayananPembelian.KeDto).ToList()));
    }

    /// <summary>Membuat pesanan pembelian ke pemasok. Stok belum bergerak sampai barang diterima.</summary>
    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PembelianDto>> Buat(BuatPembelianRequest req, CancellationToken ct)
    {
        if (req.Baris is null || req.Baris.Count == 0)
            return BadRequest(new { pesan = "Pesanan kosong. Tambahkan minimal satu barang." });

        var pemasok = await _db.Pemasok.FirstOrDefaultAsync(p => p.Id == req.PemasokId, ct);
        if (pemasok is null) return BadRequest(new { pesan = "Pemasok tidak ditemukan." });

        var tanggal = req.Tanggal ?? DateOnly.FromDateTime(DateTime.Today);

        var pembelian = new Pembelian
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("PB", ct),
            CabangId = PenggunaSaatIni.CabangId(User),
            PemasokId = req.PemasokId,
            Tanggal = tanggal,
            JatuhTempo = tanggal.AddDays(pemasok.TempoHari),
            Status = "Dipesan",
            Catatan = req.Catatan,
            DibuatOleh = PenggunaSaatIni.Id(User),
            DibuatPada = DateTimeOffset.UtcNow
        };

        try
        {
            var (baris, total) = await _pembelian.SusunBarisAsync(pembelian.Id, req.Baris, ct);
            pembelian.Baris.AddRange(baris);
            pembelian.Total = total;
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }

        _db.Pembelian.Add(pembelian);
        await _db.SaveChangesAsync(ct);

        return Ok(new PembelianDto(pembelian.Id, pembelian.Nomor, pemasok.Nama,
            pembelian.Tanggal, pembelian.Status, pembelian.Total, pembelian.JatuhTempo));
    }

    /// <summary>Memperbaiki isi pesanan yang belum ada barangnya datang.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PembelianDto>> Ubah(Guid id, UbahPembelianRequest req,
        CancellationToken ct)
    {
        try
        {
            var hasil = await _pembelian.UbahAsync(id, req, PenggunaSaatIni.CabangId(User), ct);
            var pemasok = await _db.Pemasok.AsNoTracking()
                .Where(p => p.Id == hasil.PemasokId).Select(p => p.Nama).FirstOrDefaultAsync(ct);

            return Ok(new PembelianDto(hasil.Id, hasil.Nomor, pemasok ?? "-", hasil.Tanggal,
                hasil.Status, hasil.Total, hasil.JatuhTempo));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpPost("{id:guid}/batal")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult> Batalkan(Guid id, BatalkanPembelianRequest req, CancellationToken ct)
    {
        try
        {
            var hasil = await _pembelian.BatalkanAsync(id, PenggunaSaatIni.CabangId(User),
                PenggunaSaatIni.Id(User), req.Alasan, ct);
            return Ok(new { pesan = $"Pesanan {hasil.Nomor} dibatalkan." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>
    /// Penerimaan barang: stok bertambah, harga pokok rata-rata diperbarui,
    /// dan hutang atas barang yang tiba tercatat — karena kewajiban bayar
    /// lahir saat barang benar-benar diterima.
    ///
    /// Boleh sebagian. Pesanan yang datang bertahap melahirkan satu tagihan
    /// per kedatangan, sehingga tempo bayarnya jujur mengikuti barangnya.
    /// </summary>
    [HttpPost("{id:guid}/terima")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult> Terima(Guid id, TerimaPembelianRequest req, CancellationToken ct)
    {
        try
        {
            var penerimaan = await _pembelian.TerimaAsync(id, req, PenggunaSaatIni.CabangId(User),
                PenggunaSaatIni.Id(User), ct);

            var pembelian = await _db.Pembelian.AsNoTracking()
                .FirstAsync(p => p.Id == id, ct);

            var lanjut = pembelian.Status == "Sebagian"
                ? " Masih ada sisa yang belum datang."
                : " Seluruh isi pesanan sudah lengkap.";

            return Ok(new
            {
                pesan = $"Penerimaan {penerimaan.Nomor} tercatat. Barang masuk stok dan " +
                        $"hutang Rp {penerimaan.Total:N0} tercatat ke pemasok.{lanjut}",
                penerimaan = LayananPembelian.KeDto(penerimaan),
                status = pembelian.Status
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    /// <summary>Riwayat seluruh penerimaan di cabang ini.</summary>
    [HttpGet("penerimaan")]
    public async Task<ActionResult<List<PenerimaanDto>>> DaftarPenerimaan(CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var data = await _db.Penerimaan.AsNoTracking()
            .Include(p => p.Pembelian).ThenInclude(x => x!.Pemasok)
            .Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Where(p => p.CabangId == cabangId)
            .OrderByDescending(p => p.Tanggal).ThenByDescending(p => p.DibuatPada)
            .Take(100).ToListAsync(ct);

        return Ok(data.Select(LayananPembelian.KeDto).ToList());
    }
}
