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
    private readonly LayananStok _stok;
    private readonly LayananPenomoran _nomor;

    public PembelianController(GrosiraDbContext db, LayananStok stok, LayananPenomoran nomor)
        => (_db, _stok, _nomor) = (db, stok, nomor);

    [HttpGet]
    public async Task<ActionResult<List<PembelianDto>>> Daftar(CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var data = await _db.Pembelian.AsNoTracking().Include(p => p.Pemasok)
            .Where(p => p.CabangId == cabangId)
            .OrderByDescending(p => p.Tanggal).Take(100).ToListAsync(ct);

        return Ok(data.Select(p => new PembelianDto(p.Id, p.Nomor, p.Pemasok?.Nama ?? "-",
            p.Tanggal, p.Status, p.Total, p.JatuhTempo)).ToList());
    }

    /// <summary>Membuat pesanan pembelian ke pemasok. Stok belum bergerak sampai barang diterima.</summary>
    [HttpPost]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<PembelianDto>> Buat(BuatPembelianRequest req, CancellationToken ct)
    {
        if (req.Baris.Count == 0)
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

        decimal total = 0;
        foreach (var b in req.Baris)
        {
            var faktor = await _db.ProdukSatuan.Where(s => s.ProdukId == b.ProdukId && s.Nama == b.SatuanNama)
                .Select(s => (decimal?)s.Faktor).FirstOrDefaultAsync(ct) ?? 1m;
            var subtotal = Math.Round(b.Qty * b.HargaSatuan, 2, MidpointRounding.AwayFromZero);

            pembelian.Baris.Add(new PembelianBaris
            {
                Id = Guid.NewGuid(), PembelianId = pembelian.Id, ProdukId = b.ProdukId,
                SatuanNama = b.SatuanNama, Faktor = faktor, Qty = b.Qty, QtyDasar = b.Qty * faktor,
                HargaSatuan = b.HargaSatuan, Subtotal = subtotal,
                BatchKode = b.BatchKode, Kedaluwarsa = b.Kedaluwarsa
            });
            total += subtotal;
        }

        pembelian.Total = total;
        _db.Pembelian.Add(pembelian);
        await _db.SaveChangesAsync(ct);

        return Ok(new PembelianDto(pembelian.Id, pembelian.Nomor, pemasok.Nama,
            pembelian.Tanggal, pembelian.Status, pembelian.Total, pembelian.JatuhTempo));
    }

    /// <summary>
    /// Penerimaan barang: stok bertambah, harga pokok rata-rata diperbarui,
    /// dan hutang ke pemasok tercatat — karena kewajiban bayar lahir saat barang diterima.
    /// </summary>
    [HttpPost("{id:guid}/terima")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult> Terima(Guid id, CancellationToken ct)
    {
        var pembelian = await _db.Pembelian.Include(p => p.Baris).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pembelian is null) return NotFound();
        if (pembelian.Status == "Diterima")
            return BadRequest(new { pesan = "Pesanan ini sudah diterima sebelumnya." });

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var b in pembelian.Baris)
        {
            var hargaPokokDasar = b.Faktor == 0 ? b.HargaSatuan : b.HargaSatuan / b.Faktor;
            await _stok.MasukAsync(pembelian.CabangId, b.ProdukId, b.QtyDasar, hargaPokokDasar,
                "Pembelian", pembelian.Id, pembelian.Nomor, ct: ct);
        }

        pembelian.Status = "Diterima";

        _db.Hutang.Add(new Hutang
        {
            Id = Guid.NewGuid(),
            PemasokId = pembelian.PemasokId,
            PembelianId = pembelian.Id,
            Tanggal = pembelian.Tanggal,
            JatuhTempo = pembelian.JatuhTempo ?? pembelian.Tanggal,
            Jumlah = pembelian.Total,
            Terbayar = pembelian.Terbayar,
            Status = pembelian.Terbayar >= pembelian.Total ? "Lunas" : "Terbuka"
        });

        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return Ok(new
        {
            pesan = $"Barang pada {pembelian.Nomor} sudah masuk stok. " +
                    $"Hutang Rp {pembelian.Total:N0} tercatat ke pemasok."
        });
    }
}

[ApiController]
[Authorize]
[Route("api/stok")]
public class StokController : ControllerBase
{
    private readonly GrosiraDbContext _db;
    private readonly LayananStok _stok;
    private readonly LayananPenomoran _nomor;

    public StokController(GrosiraDbContext db, LayananStok stok, LayananPenomoran nomor)
        => (_db, _stok, _nomor) = (db, stok, nomor);

    /// <summary>Kartu stok satu produk: setiap pergerakan beserta saldo berjalan.</summary>
    [HttpGet("kartu/{produkId:guid}")]
    public async Task<ActionResult> Kartu(Guid produkId, [FromQuery] int batas = 100, CancellationToken ct = default)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var data = await _db.KartuStok.AsNoTracking()
            .Where(k => k.CabangId == cabangId && k.ProdukId == produkId)
            .OrderByDescending(k => k.Waktu).ThenByDescending(k => k.Id)
            .Take(Math.Clamp(batas, 1, 500))
            .Select(k => new { k.Waktu, k.Jenis, k.ReferensiNomor, k.QtyMasuk, k.QtyKeluar, k.SaldoDasar, k.Catatan })
            .ToListAsync(ct);
        return Ok(data);
    }

    [HttpGet("menipis")]
    public async Task<ActionResult<List<StokMenipisDto>>> Menipis(CancellationToken ct)
    {
        var cabangId = PenggunaSaatIni.CabangId(User);
        var data = await _db.Stok.AsNoTracking().Include(s => s.Produk)
            .Where(s => s.CabangId == cabangId && s.Produk!.Aktif
                        && s.Produk.TitikPesanUlang > 0 && s.QtyDasar <= s.Produk.TitikPesanUlang)
            .OrderBy(s => s.QtyDasar)
            .ToListAsync(ct);

        return Ok(data.Select(s => new StokMenipisDto(
            s.ProdukId, s.Produk!.Kode, s.Produk.Nama, s.QtyDasar, s.Produk.SatuanDasar,
            s.Produk.TitikPesanUlang,
            // usulan sederhana: isi kembali sampai dua kali titik pesan ulang
            Math.Max(0, s.Produk.TitikPesanUlang * 2 - s.QtyDasar))).ToList());
    }

    /// <summary>Opname digital: masukkan hitungan fisik, sistem menghitung selisih dan menyesuaikan saldo.</summary>
    [HttpPost("opname")]
    [Authorize(Roles = "Pemilik,Admin,Gudang")]
    public async Task<ActionResult<HasilOpnameDto>> Opname(BuatOpnameRequest req, CancellationToken ct)
    {
        if (req.Baris.Count == 0)
            return BadRequest(new { pesan = "Belum ada barang yang dihitung." });

        var cabangId = PenggunaSaatIni.CabangId(User);
        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        var opname = new Opname
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("OP", ct),
            CabangId = cabangId,
            Tanggal = DateOnly.FromDateTime(DateTime.Today),
            Status = "Selesai",
            DibuatOleh = PenggunaSaatIni.Id(User),
            DibuatPada = DateTimeOffset.UtcNow
        };

        decimal nilaiSelisihTotal = 0, nilaiSistemTotal = 0;
        var barisDto = new List<BarisHasilOpnameDto>();

        foreach (var b in req.Baris)
        {
            var produk = await _db.Produk.FirstOrDefaultAsync(p => p.Id == b.ProdukId, ct);
            if (produk is null) continue;

            var qtySistem = await _stok.SaldoAsync(cabangId, b.ProdukId, ct);
            var selisih = await _stok.SesuaikanAsync(cabangId, b.ProdukId, b.QtyFisik, opname.Id, opname.Nomor, ct);
            var nilaiSelisih = Math.Round(selisih * produk.HargaPokokRata, 2, MidpointRounding.AwayFromZero);

            opname.Baris.Add(new OpnameBaris
            {
                Id = Guid.NewGuid(), OpnameId = opname.Id, ProdukId = b.ProdukId,
                QtySistem = qtySistem, QtyFisik = b.QtyFisik, Selisih = selisih, NilaiSelisih = nilaiSelisih
            });

            nilaiSelisihTotal += Math.Abs(nilaiSelisih);
            nilaiSistemTotal += Math.Abs(qtySistem * produk.HargaPokokRata);
            barisDto.Add(new BarisHasilOpnameDto(produk.Nama, qtySistem, b.QtyFisik, selisih, nilaiSelisih));
        }

        _db.Opname.Add(opname);
        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        var persen = nilaiSistemTotal == 0 ? 0
            : Math.Round(nilaiSelisihTotal / nilaiSistemTotal * 100, 2, MidpointRounding.AwayFromZero);

        return Ok(new HasilOpnameDto(opname.Id, opname.Nomor, opname.Tanggal,
            nilaiSelisihTotal, persen, barisDto));
    }
}
