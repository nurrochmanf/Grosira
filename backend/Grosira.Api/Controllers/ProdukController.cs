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
[Route("api/produk")]
public class ProdukController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    public ProdukController(GrosiraDbContext db) => _db = db;

    /// <summary>Pencarian untuk layar kasir: cocokkan nama, kode, atau barcode.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProdukDto>>> Cari(
        [FromQuery] string? q, [FromQuery] int batas = 25, [FromQuery] bool termasukNonaktif = false,
        CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);

        var query = _db.Produk.AsNoTracking().Include(p => p.Satuan).Include(p => p.Kategori)
            .Where(p => termasukNonaktif || p.Aktif);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var k = q.Trim().ToLower();
            query = query.Where(p => p.Nama.ToLower().Contains(k)
                                     || p.Kode.ToLower().Contains(k)
                                     || (p.Barcode != null && p.Barcode == q.Trim()));
        }

        var produk = await query.OrderBy(p => p.Nama).Take(Math.Clamp(batas, 1, 200)).ToListAsync(ct);
        var ids = produk.Select(p => p.Id).ToList();

        var stok = await _db.Stok.AsNoTracking()
            .Where(s => s.CabangId == cabangId && ids.Contains(s.ProdukId))
            .ToDictionaryAsync(s => s.ProdukId, s => s.QtyDasar, ct);

        return Ok(produk.Select(p => KeDto(p, stok.GetValueOrDefault(p.Id))).ToList());
    }

    [HttpGet("barcode/{kode}")]
    public async Task<ActionResult<ProdukDto>> PerBarcode(string kode, CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);

        var produk = await _db.Produk.AsNoTracking().Include(p => p.Satuan).Include(p => p.Kategori)
            .FirstOrDefaultAsync(p => p.Aktif && (p.Barcode == kode || p.Satuan.Any(s => s.Barcode == kode)), ct);

        if (produk is null) return NotFound(new { pesan = $"Barcode {kode} belum terdaftar." });

        var qty = await _db.Stok.Where(s => s.CabangId == cabangId && s.ProdukId == produk.Id)
            .Select(s => s.QtyDasar).FirstOrDefaultAsync(ct);

        return Ok(KeDto(produk, qty));
    }

    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<ProdukDto>> Simpan(SimpanProdukRequest req, CancellationToken ct)
    {
        if (await _db.Produk.AnyAsync(p => p.Kode == req.Kode, ct))
            return Conflict(new { pesan = $"Kode {req.Kode} sudah dipakai produk lain." });

        var produk = new Produk
        {
            Id = Guid.NewGuid(), Kode = req.Kode, Barcode = req.Barcode, Nama = req.Nama,
            KategoriId = req.KategoriId, SatuanDasar = req.SatuanDasar,
            HargaJualDasar = req.HargaJualDasar, HargaMinimum = req.HargaMinimum,
            TitikPesanUlang = req.TitikPesanUlang, DibuatPada = DateTimeOffset.UtcNow
        };

        var satuan = req.Satuan?.Count > 0
            ? req.Satuan
            : new List<SatuanDto> { new(req.SatuanDasar, 1, req.Barcode, 1) };

        foreach (var s in satuan)
            produk.Satuan.Add(new ProdukSatuan
            {
                Id = Guid.NewGuid(), ProdukId = produk.Id, Nama = s.Nama,
                Faktor = s.Faktor, Barcode = s.Barcode, Urutan = s.Urutan
            });

        _db.Produk.Add(produk);
        _db.Stok.Add(new Stok
        {
            CabangId = PenggunaSaatIni.CabangId(User), ProdukId = produk.Id,
            QtyDasar = 0, DiperbaruiPada = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        return Ok(KeDto(produk, 0));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<ProdukDto>> Ubah(Guid id, SimpanProdukRequest req, CancellationToken ct)
    {
        var produk = await _db.Produk.Include(p => p.Satuan).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (produk is null) return NotFound();

        produk.Kode = req.Kode; produk.Barcode = req.Barcode; produk.Nama = req.Nama;
        produk.KategoriId = req.KategoriId; produk.SatuanDasar = req.SatuanDasar;
        produk.HargaJualDasar = req.HargaJualDasar; produk.HargaMinimum = req.HargaMinimum;
        produk.TitikPesanUlang = req.TitikPesanUlang; produk.Aktif = req.Aktif;

        if (req.Satuan?.Count > 0)
        {
            _db.ProdukSatuan.RemoveRange(produk.Satuan);
            foreach (var s in req.Satuan)
                _db.ProdukSatuan.Add(new ProdukSatuan
                {
                    Id = Guid.NewGuid(), ProdukId = produk.Id, Nama = s.Nama,
                    Faktor = s.Faktor, Barcode = s.Barcode, Urutan = s.Urutan
                });
        }

        await _db.SaveChangesAsync(ct);

        var qty = await _db.Stok.Where(s => s.ProdukId == id && s.CabangId == PenggunaSaatIni.CabangId(User))
            .Select(s => s.QtyDasar).FirstOrDefaultAsync(ct);
        return Ok(KeDto(produk, qty));
    }

    private static ProdukDto KeDto(Produk p, decimal stokDasar) => new(
        p.Id, p.Kode, p.Barcode, p.Nama, p.Kategori?.Nama, p.KategoriId, p.SatuanDasar,
        p.HargaJualDasar, p.HargaMinimum, p.HargaPokokRata, p.TitikPesanUlang,
        stokDasar, p.Aktif,
        p.Satuan.OrderBy(s => s.Urutan).Select(s => new SatuanDto(s.Nama, s.Faktor, s.Barcode, s.Urutan, s.Id)).ToList());
}
