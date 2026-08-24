using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Grosira.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Controllers;

/// <summary>
/// Mengelola daftar harga: level harga dan aturan harga bertingkat.
///
/// Sebelum ini aturan harga hanya bisa diisi lewat SQL, padahal harga adalah
/// hal yang paling sering berubah di toko grosir dan yang paling tidak boleh
/// menunggu orang teknis. Perubahan harga dibatasi Pemilik dan Admin karena
/// satu baris di sini menentukan uang yang masuk dari setiap nota berikutnya.
/// </summary>
[ApiController]
[Authorize]
[Route("api/harga")]
public class HargaController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananHarga _harga;

    public HargaController(GrosiraDbContext db, LayananHarga harga) => (_db, _harga) = (db, harga);

    // ------------------------------------------------------------
    // Level harga
    // ------------------------------------------------------------

    [HttpGet("level")]
    public async Task<ActionResult<List<LevelHargaDto>>> DaftarLevel(CancellationToken ct)
    {
        var level = await _db.LevelHarga.AsNoTracking().OrderBy(l => l.Urutan).ThenBy(l => l.Nama)
            .ToListAsync(ct);

        var pakai = await _db.AturanHarga.AsNoTracking()
            .Where(a => a.LevelHargaId != null)
            .GroupBy(a => a.LevelHargaId!.Value)
            .Select(g => new { g.Key, Jumlah = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Jumlah, ct);

        return Ok(level.Select(l => new LevelHargaDto(l.Id, l.Nama, l.Urutan,
            pakai.TryGetValue(l.Id, out var n) ? n : 0)).ToList());
    }

    [HttpPost("level")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<LevelHargaDto>> BuatLevel(SimpanLevelHargaRequest req, CancellationToken ct)
    {
        var nama = (req.Nama ?? "").Trim();
        if (nama.Length == 0) return BadRequest(new { pesan = "Nama level harga wajib diisi." });

        if (await _db.LevelHarga.AnyAsync(l => l.Nama.ToLower() == nama.ToLower(), ct))
            return BadRequest(new { pesan = $"Level harga \"{nama}\" sudah ada." });

        var level = new LevelHarga { Id = Guid.NewGuid(), Nama = nama, Urutan = req.Urutan };
        _db.LevelHarga.Add(level);
        await _db.SaveChangesAsync(ct);

        return Ok(new LevelHargaDto(level.Id, level.Nama, level.Urutan, 0));
    }

    [HttpPut("level/{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<LevelHargaDto>> UbahLevel(Guid id, SimpanLevelHargaRequest req,
        CancellationToken ct)
    {
        var level = await _db.LevelHarga.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (level is null) return NotFound();

        var nama = (req.Nama ?? "").Trim();
        if (nama.Length == 0) return BadRequest(new { pesan = "Nama level harga wajib diisi." });

        if (await _db.LevelHarga.AnyAsync(l => l.Id != id && l.Nama.ToLower() == nama.ToLower(), ct))
            return BadRequest(new { pesan = $"Level harga \"{nama}\" sudah ada." });

        level.Nama = nama;
        level.Urutan = req.Urutan;
        await _db.SaveChangesAsync(ct);

        var jumlah = await _db.AturanHarga.CountAsync(a => a.LevelHargaId == id, ct);
        return Ok(new LevelHargaDto(level.Id, level.Nama, level.Urutan, jumlah));
    }

    /// <summary>
    /// Level yang masih dipakai tidak dihapus. Menghapusnya akan membuat
    /// pelanggan kehilangan tingkat harganya diam-diam, dan itu baru ketahuan
    /// saat kasir menagih dengan harga yang salah.
    /// </summary>
    [HttpDelete("level/{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult> HapusLevel(Guid id, CancellationToken ct)
    {
        var level = await _db.LevelHarga.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (level is null) return NotFound();

        var dipakaiPelanggan = await _db.Pelanggan.CountAsync(p => p.LevelHargaId == id, ct);
        var dipakaiAturan = await _db.AturanHarga.CountAsync(a => a.LevelHargaId == id, ct);

        if (dipakaiPelanggan > 0 || dipakaiAturan > 0)
            return BadRequest(new
            {
                pesan = $"Level \"{level.Nama}\" masih dipakai {dipakaiPelanggan} pelanggan " +
                        $"dan {dipakaiAturan} aturan harga. Pindahkan dulu sebelum dihapus."
            });

        _db.LevelHarga.Remove(level);
        await _db.SaveChangesAsync(ct);
        return Ok(new { pesan = $"Level harga \"{level.Nama}\" dihapus." });
    }

    // ------------------------------------------------------------
    // Aturan harga
    // ------------------------------------------------------------

    [HttpGet("aturan")]
    public async Task<ActionResult<List<AturanHargaDto>>> DaftarAturan(
        [FromQuery] Guid? produkId, [FromQuery] Guid? pelangganId, CancellationToken ct)
    {
        var q = _db.AturanHarga.AsNoTracking().AsQueryable();
        if (produkId is not null) q = q.Where(a => a.ProdukId == produkId);
        if (pelangganId is not null) q = q.Where(a => a.PelangganId == pelangganId);

        var aturan = await q.OrderBy(a => a.ProdukId).ThenBy(a => a.QtyMinDasar).Take(500).ToListAsync(ct);
        return Ok(await KeDtoAsync(aturan, ct));
    }

    [HttpPost("aturan")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<AturanHargaDto>> BuatAturan(SimpanAturanHargaRequest req,
        CancellationToken ct)
    {
        try
        {
            var aturan = new AturanHarga { Id = Guid.NewGuid() };
            await IsiAsync(aturan, req, ct);

            if (await BentrokAsync(aturan, ct))
                return BadRequest(new { pesan = PesanBentrok });

            _db.AturanHarga.Add(aturan);
            await _db.SaveChangesAsync(ct);

            return Ok((await KeDtoAsync(new List<AturanHarga> { aturan }, ct)).Single());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpPut("aturan/{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult<AturanHargaDto>> UbahAturan(Guid id, SimpanAturanHargaRequest req,
        CancellationToken ct)
    {
        var aturan = await _db.AturanHarga.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (aturan is null) return NotFound();

        try
        {
            await IsiAsync(aturan, req, ct);

            if (await BentrokAsync(aturan, ct))
                return BadRequest(new { pesan = PesanBentrok });

            await _db.SaveChangesAsync(ct);
            return Ok((await KeDtoAsync(new List<AturanHarga> { aturan }, ct)).Single());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { pesan = ex.Message });
        }
    }

    [HttpDelete("aturan/{id:guid}")]
    [Authorize(Roles = "Pemilik,Admin")]
    public async Task<ActionResult> HapusAturan(Guid id, CancellationToken ct)
    {
        var aturan = await _db.AturanHarga.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (aturan is null) return NotFound();

        _db.AturanHarga.Remove(aturan);
        await _db.SaveChangesAsync(ct);
        return Ok(new { pesan = "Aturan harga dihapus." });
    }

    /// <summary>
    /// Pratinjau: harga yang akan keluar di kasir untuk tiap satuan pada satu
    /// kuantitas. Dipakai supaya orang yang menyusun daftar harga melihat
    /// akibat aturannya sebelum pelanggan yang menemukannya lebih dulu.
    /// </summary>
    [HttpGet("simulasi")]
    public async Task<ActionResult<List<SimulasiHargaBarisDto>>> Simulasi(
        [FromQuery] Guid produkId, [FromQuery] decimal qty, [FromQuery] Guid? pelangganId,
        CancellationToken ct)
    {
        if (qty <= 0) qty = 1;

        var produk = await _db.Produk.AsNoTracking().Include(p => p.Satuan)
            .FirstOrDefaultAsync(p => p.Id == produkId, ct);
        if (produk is null) return NotFound();

        var hasil = new List<SimulasiHargaBarisDto>();

        // Satuan dasar selalu ikut ditampilkan walau tidak terdaftar sebagai
        // satuan jual, karena itulah pembanding semua harga lainnya.
        var daftar = produk.Satuan.OrderBy(s => s.Faktor)
            .Select(s => (Id: (Guid?)s.Id, s.Nama, s.Faktor)).ToList();

        if (!daftar.Any(s => s.Faktor == 1))
            daftar.Insert(0, (null, produk.SatuanDasar, 1m));

        foreach (var s in daftar)
        {
            var h = await _harga.HitungAsync(produkId, qty * s.Faktor, pelangganId, s.Faktor, s.Id, ct);
            hasil.Add(new SimulasiHargaBarisDto(s.Nama, s.Faktor, qty,
                h.HargaSatuan, h.HargaDasar, h.Sumber, h.KenaHargaMinimum));
        }

        return Ok(hasil);
    }

    // ------------------------------------------------------------
    // Pembantu
    // ------------------------------------------------------------

    private const string PesanBentrok =
        "Sudah ada aturan dengan sasaran yang persis sama (barang, pelanggan/level, satuan, " +
        "dan kuantitas minimum). Ubah aturan yang ada, karena dua aturan kembar membuat harga " +
        "mana yang menang menjadi kebetulan.";

    private async Task IsiAsync(AturanHarga aturan, SimpanAturanHargaRequest req, CancellationToken ct)
    {
        var produk = await _db.Produk.AsNoTracking().FirstOrDefaultAsync(p => p.Id == req.ProdukId, ct)
            ?? throw new InvalidOperationException("Barang tidak ditemukan.");

        if (req.PelangganId is not null && req.LevelHargaId is not null)
            throw new InvalidOperationException(
                "Pilih salah satu: harga khusus pelanggan atau harga level. Harga khusus " +
                "seorang pelanggan sudah lebih spesifik daripada levelnya, jadi mengisi " +
                "keduanya tidak menambah arti apa pun.");

        decimal faktor = 1m;
        if (req.SatuanId is not null)
        {
            var satuan = await _db.ProdukSatuan.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == req.SatuanId, ct)
                ?? throw new InvalidOperationException("Satuan tidak ditemukan.");

            if (satuan.ProdukId != req.ProdukId)
                throw new InvalidOperationException("Satuan itu bukan milik barang yang dipilih.");

            faktor = satuan.Faktor;
        }

        if (req.HargaSatuan <= 0)
            throw new InvalidOperationException("Harga harus lebih besar dari nol.");

        if (req.QtyMinSatuan < 0)
            throw new InvalidOperationException("Kuantitas minimum tidak boleh negatif.");

        if (req.BerlakuMulai is not null && req.BerlakuSampai is not null
            && req.BerlakuSampai < req.BerlakuMulai)
            throw new InvalidOperationException("Tanggal berlaku sampai mendahului tanggal mulai.");

        // Empat angka di belakang koma: harga per dus yang tidak habis dibagi
        // isinya tetap kembali ke rupiah utuh saat dikalikan lagi di kasir.
        var hargaDasar = Math.Round(req.HargaSatuan / faktor, 4, MidpointRounding.AwayFromZero);

        // Ditolak di sini, bukan dibiarkan lalu dinaikkan diam-diam saat menjual.
        // Aturan yang tersimpan harus berarti persis seperti yang tertulis;
        // kalau tidak, daftar harga berbohong kepada yang menyusunnya.
        if (produk.HargaMinimum > 0 && hargaDasar < produk.HargaMinimum)
        {
            var minimumSatuan = Math.Round(produk.HargaMinimum * faktor, 2, MidpointRounding.AwayFromZero);
            throw new InvalidOperationException(
                $"Harga ini setara Rp {hargaDasar:N2} per {produk.SatuanDasar}, di bawah harga " +
                $"minimum {produk.Nama} (Rp {produk.HargaMinimum:N2} per {produk.SatuanDasar} " +
                $"= Rp {minimumSatuan:N0} untuk satuan ini). Naikkan harganya, atau turunkan " +
                "harga minimum barang bila memang itu yang dimaksud.");
        }

        aturan.ProdukId = req.ProdukId;
        aturan.SatuanId = req.SatuanId;
        aturan.LevelHargaId = req.LevelHargaId;
        aturan.PelangganId = req.PelangganId;
        aturan.QtyMinDasar = Math.Round(req.QtyMinSatuan * faktor, 3, MidpointRounding.AwayFromZero);
        aturan.HargaDasar = hargaDasar;
        aturan.BerlakuMulai = req.BerlakuMulai;
        aturan.BerlakuSampai = req.BerlakuSampai;
        aturan.Aktif = req.Aktif;
    }

    private async Task<bool> BentrokAsync(AturanHarga aturan, CancellationToken ct)
        => await _db.AturanHarga.AsNoTracking().AnyAsync(a =>
               a.Id != aturan.Id
               && a.ProdukId == aturan.ProdukId
               && a.PelangganId == aturan.PelangganId
               && a.LevelHargaId == aturan.LevelHargaId
               && a.SatuanId == aturan.SatuanId
               && a.QtyMinDasar == aturan.QtyMinDasar, ct);

    private async Task<List<AturanHargaDto>> KeDtoAsync(List<AturanHarga> aturan, CancellationToken ct)
    {
        var produkIds = aturan.Select(a => a.ProdukId).Distinct().ToList();
        var satuanIds = aturan.Where(a => a.SatuanId != null).Select(a => a.SatuanId!.Value).Distinct().ToList();
        var levelIds = aturan.Where(a => a.LevelHargaId != null).Select(a => a.LevelHargaId!.Value).Distinct().ToList();
        var pelangganIds = aturan.Where(a => a.PelangganId != null).Select(a => a.PelangganId!.Value).Distinct().ToList();

        var produk = await _db.Produk.AsNoTracking().Where(p => produkIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Nama, p.SatuanDasar }).ToDictionaryAsync(p => p.Id, ct);
        var satuan = await _db.ProdukSatuan.AsNoTracking().Where(s => satuanIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Nama, s.Faktor }).ToDictionaryAsync(s => s.Id, ct);
        var level = await _db.LevelHarga.AsNoTracking().Where(l => levelIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.Nama, ct);
        var pelanggan = await _db.Pelanggan.AsNoTracking().Where(p => pelangganIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Nama, ct);

        return aturan.Select(a =>
        {
            var p = produk.TryGetValue(a.ProdukId, out var pp) ? pp : null;
            var s = a.SatuanId is not null && satuan.TryGetValue(a.SatuanId.Value, out var ss) ? ss : null;
            var faktor = s?.Faktor ?? 1m;

            return new AturanHargaDto(
                a.Id, a.ProdukId, p?.Nama ?? "-", p?.SatuanDasar ?? "pcs",
                a.SatuanId, s?.Nama, faktor,
                a.LevelHargaId, a.LevelHargaId is not null && level.TryGetValue(a.LevelHargaId.Value, out var ln) ? ln : null,
                a.PelangganId, a.PelangganId is not null && pelanggan.TryGetValue(a.PelangganId.Value, out var pn) ? pn : null,
                a.QtyMinDasar, faktor == 0 ? a.QtyMinDasar : Math.Round(a.QtyMinDasar / faktor, 3),
                a.HargaDasar, Math.Round(a.HargaDasar * faktor, 2, MidpointRounding.AwayFromZero),
                a.BerlakuMulai, a.BerlakuSampai, a.Aktif);
        }).ToList();
    }
}
