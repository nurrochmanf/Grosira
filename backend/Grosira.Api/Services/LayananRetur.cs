using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Retur barang, dua arah: kembali dari pelanggan (retur penjualan) dan
/// dikembalikan ke pemasok (retur pembelian).
///
/// Nota dan pesanan aslinya tidak pernah diubah. Keduanya tetap menjadi bukti
/// apa yang benar-benar terjadi hari itu; retur adalah dokumen tersendiri yang
/// mengoreksi stok, uang, dan laba. Karena itu kuantitas yang boleh diretur
/// selalu dihitung sebagai "yang keluar dulu, dikurangi yang sudah pernah kembali".
/// </summary>
public class LayananRetur
{
    private readonly GrosiraDbContext _db;
    private readonly LayananStok _stok;
    private readonly LayananPenomoran _nomor;
    private readonly LayananShift _shift;

    public LayananRetur(GrosiraDbContext db, LayananStok stok, LayananPenomoran nomor, LayananShift shift)
        => (_db, _stok, _nomor, _shift) = (db, stok, nomor, shift);

    // ------------------------------------------------------------
    // Retur penjualan
    // ------------------------------------------------------------
    public async Task<ReturPenjualan> ReturPenjualanAsync(BuatReturPenjualanRequest req,
        Guid cabangId, Guid penggunaId, CancellationToken ct = default)
    {
        var diminta = Bersihkan(req.Baris);

        var penjualan = await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .FirstOrDefaultAsync(p => p.Id == req.PenjualanId && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Nota tidak ditemukan di cabang ini.");

        if (penjualan.Status != "Selesai")
            throw new InvalidOperationException($"Nota {penjualan.Nomor} sudah dibatalkan, tidak bisa diretur.");

        var sudah = await SudahDireturPenjualanAsync(penjualan.Id, ct);

        // Diskon nota berlaku untuk seluruh isi nota, jadi nilai yang dikembalikan
        // ikut menyusut dengan proporsi yang sama seperti saat barang dijual.
        var faktorNota = penjualan.Subtotal == 0 ? 1m : penjualan.Total / penjualan.Subtotal;

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        var shiftAktif = await _shift.AktifAsync(penggunaId, ct);

        var retur = new ReturPenjualan
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("RJ", ct),
            CabangId = cabangId,
            PenjualanId = penjualan.Id,
            ShiftId = shiftAktif?.Id,
            Waktu = DateTimeOffset.UtcNow,
            Alasan = req.Alasan,
            DibuatOleh = penggunaId,
            DibuatPada = DateTimeOffset.UtcNow
        };

        decimal total = 0, hppTotal = 0;

        foreach (var (barisId, qty) in diminta)
        {
            var asal = penjualan.Baris.FirstOrDefault(b => b.Id == barisId)
                ?? throw new InvalidOperationException("Baris yang diretur bukan bagian dari nota ini.");

            var sisa = asal.Qty - (sudah.TryGetValue(asal.Id, out var s) ? s : 0);
            if (qty > sisa)
                throw new InvalidOperationException(
                    $"{asal.Produk?.Nama} hanya bisa diretur {sisa:0.###} {asal.SatuanNama}; " +
                    $"sisanya sudah pernah dikembalikan.");

            var qtyDasar = qty * asal.Faktor;

            // Nilai per baris dihitung sebanding dengan kuantitas yang kembali,
            // sehingga diskon baris maupun diskon nota ikut terbawa.
            var subtotal = asal.Qty == 0 ? 0
                : Math.Round(asal.Subtotal * (qty / asal.Qty) * faktorNota, 2, MidpointRounding.AwayFromZero);
            var hppBaris = Math.Round(asal.HppDasar * qtyDasar, 2, MidpointRounding.AwayFromZero);

            // Barang masuk kembali dengan harga pokok saat ia dijual, bukan harga
            // pokok hari ini — supaya rata-rata bergerak tidak ikut bergeser.
            await _stok.MasukAsync(cabangId, asal.ProdukId, qtyDasar, asal.HppDasar,
                "Retur", retur.Id, retur.Nomor, $"Retur nota {penjualan.Nomor}", ct);

            retur.Baris.Add(new ReturPenjualanBaris
            {
                Id = Guid.NewGuid(),
                ReturId = retur.Id,
                PenjualanBarisId = asal.Id,
                ProdukId = asal.ProdukId,
                SatuanNama = asal.SatuanNama,
                Faktor = asal.Faktor,
                Qty = qty,
                QtyDasar = qtyDasar,
                HargaSatuan = asal.HargaSatuan,
                Subtotal = subtotal,
                HppDasar = asal.HppDasar,
                LabaKoreksi = subtotal - hppBaris
            });

            total += subtotal;
            hppTotal += hppBaris;
        }

        retur.Total = total;
        retur.HppTotal = hppTotal;
        retur.LabaKoreksi = total - hppTotal;

        // Nota tempo: uangnya belum pernah diterima, jadi yang dikurangi adalah
        // tagihannya. Kelebihannya — bila piutang sudah terlanjur dilunasi —
        // baru dikembalikan sebagai uang.
        if (penjualan.MetodeBayar == "Tempo")
        {
            var piutang = await _db.Piutang
                .FirstOrDefaultAsync(p => p.PenjualanId == penjualan.Id && p.Status != "Batal", ct);

            if (piutang is not null)
            {
                var sisaTagihan = Math.Max(0, piutang.Jumlah - piutang.Terbayar);
                var potong = Math.Min(total, sisaTagihan);

                piutang.Jumlah -= potong;
                if (piutang.Terbayar >= piutang.Jumlah) piutang.Status = "Lunas";

                retur.MengurangiPiutang = potong;
            }
            retur.DikembalikanTunai = total - retur.MengurangiPiutang;
        }
        else
        {
            retur.DikembalikanTunai = total;
        }

        _db.ReturPenjualan.Add(retur);
        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return await _db.ReturPenjualan.AsNoTracking()
            .Include(r => r.Penjualan).ThenInclude(p => p!.Pelanggan)
            .Include(r => r.Baris).ThenInclude(b => b.Produk)
            .FirstAsync(r => r.Id == retur.Id, ct);
    }

    // ------------------------------------------------------------
    // Retur pembelian
    // ------------------------------------------------------------
    public async Task<ReturPembelian> ReturPembelianAsync(BuatReturPembelianRequest req,
        Guid cabangId, Guid penggunaId, CancellationToken ct = default)
    {
        var diminta = Bersihkan(req.Baris);

        var pembelian = await _db.Pembelian.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pemasok)
            .FirstOrDefaultAsync(p => p.Id == req.PembelianId && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Pesanan pembelian tidak ditemukan di cabang ini.");

        // Sebelum barang diterima, stok belum bergerak dan hutang belum lahir —
        // yang perlu dilakukan adalah membatalkan pesanan, bukan meretur.
        // "Sebagian" ikut diterima: barang yang sudah datang boleh dikembalikan
        // walaupun sisa pesanannya masih dalam perjalanan.
        if (pembelian.Status != "Diterima" && pembelian.Status != "Sebagian")
            throw new InvalidOperationException(
                $"Pesanan {pembelian.Nomor} belum ada barang yang diterima, jadi belum ada yang bisa dikembalikan. " +
                "Pesanan yang tidak jadi dibatalkan, bukan diretur.");

        var sudah = await SudahDireturPembelianAsync(pembelian.Id, ct);

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        var retur = new ReturPembelian
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("RB", ct),
            CabangId = cabangId,
            PembelianId = pembelian.Id,
            PemasokId = pembelian.PemasokId,
            Tanggal = DateOnly.FromDateTime(DateTime.Today),
            Alasan = req.Alasan,
            DibuatOleh = penggunaId,
            DibuatPada = DateTimeOffset.UtcNow
        };

        decimal total = 0;

        foreach (var (barisId, qty) in diminta)
        {
            var asal = pembelian.Baris.FirstOrDefault(b => b.Id == barisId)
                ?? throw new InvalidOperationException("Baris yang diretur bukan bagian dari pesanan ini.");

            // Batasnya adalah yang sudah benar-benar tiba, bukan yang dipesan:
            // barang yang belum datang tidak mungkin dikembalikan.
            var sisa = asal.QtyDiterima - (sudah.TryGetValue(asal.Id, out var s) ? s : 0);
            if (qty > sisa)
                throw new InvalidOperationException(
                    $"{asal.Produk?.Nama} hanya bisa diretur {sisa:0.###} {asal.SatuanNama} — " +
                    $"dari {asal.QtyDiterima:0.###} yang sudah diterima, sisanya sudah pernah dikembalikan.");

            var qtyDasar = qty * asal.Faktor;
            var subtotal = Math.Round(asal.HargaSatuan * qty, 2, MidpointRounding.AwayFromZero);

            // Barang keluar memakai harga pokok rata-rata yang berlaku sekarang,
            // sama seperti jalur keluar lainnya. Stok tidak boleh minus: kalau
            // barangnya sudah telanjur terjual, retur ini memang tidak bisa dilakukan.
            await _stok.KeluarAsync(cabangId, asal.ProdukId, qtyDasar, "Retur",
                retur.Id, retur.Nomor, izinkanMinus: false,
                catatan: $"Retur ke pemasok atas {pembelian.Nomor}", ct: ct);

            retur.Baris.Add(new ReturPembelianBaris
            {
                Id = Guid.NewGuid(),
                ReturId = retur.Id,
                PembelianBarisId = asal.Id,
                ProdukId = asal.ProdukId,
                SatuanNama = asal.SatuanNama,
                Faktor = asal.Faktor,
                Qty = qty,
                QtyDasar = qtyDasar,
                HargaSatuan = asal.HargaSatuan,
                Subtotal = subtotal
            });

            total += subtotal;
        }

        retur.Total = total;

        // Barang yang dikembalikan mengurangi kewajiban bayar. Yang dipotong hanya
        // sebatas tagihan yang belum dibayar; bila hutangnya sudah lunas, penggantian
        // uangnya menjadi urusan kesepakatan dengan pemasok dan dicatat di luar sistem.
        // Satu pesanan yang datang bertahap punya beberapa tagihan. Potongannya
        // dijatuhkan pada yang paling dekat jatuh tempo lebih dulu, karena itu
        // yang paling cepat menjadi tunggakan bila dibiarkan.
        var daftarHutang = await _db.Hutang
            .Where(h => h.PembelianId == pembelian.Id && h.Status != "Batal")
            .OrderBy(h => h.JatuhTempo).ThenBy(h => h.Tanggal)
            .ToListAsync(ct);

        var belumTerpotong = total;

        foreach (var hutang in daftarHutang)
        {
            if (belumTerpotong <= 0) break;

            var sisaTagihan = Math.Max(0, hutang.Jumlah - hutang.Terbayar);
            if (sisaTagihan <= 0) continue;

            var potong = Math.Min(belumTerpotong, sisaTagihan);

            hutang.Jumlah -= potong;
            if (hutang.Terbayar >= hutang.Jumlah) hutang.Status = "Lunas";

            retur.MengurangiHutang += potong;
            belumTerpotong -= potong;
        }

        _db.ReturPembelian.Add(retur);
        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return await _db.ReturPembelian.AsNoTracking()
            .Include(r => r.Pemasok).Include(r => r.Pembelian)
            .Include(r => r.Baris).ThenInclude(b => b.Produk)
            .FirstAsync(r => r.Id == retur.Id, ct);
    }

    // ------------------------------------------------------------
    // Bantuan
    // ------------------------------------------------------------
    /// <summary>Kuantitas yang sudah pernah diretur, per baris nota.</summary>
    public async Task<Dictionary<Guid, decimal>> SudahDireturPenjualanAsync(Guid penjualanId,
        CancellationToken ct = default)
        => await _db.ReturPenjualanBaris.AsNoTracking()
            .Where(rb => _db.ReturPenjualan.Any(r => r.Id == rb.ReturId && r.PenjualanId == penjualanId))
            .GroupBy(rb => rb.PenjualanBarisId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

    /// <summary>Kuantitas yang sudah pernah dikembalikan ke pemasok, per baris pesanan.</summary>
    public async Task<Dictionary<Guid, decimal>> SudahDireturPembelianAsync(Guid pembelianId,
        CancellationToken ct = default)
        => await _db.ReturPembelianBaris.AsNoTracking()
            .Where(rb => _db.ReturPembelian.Any(r => r.Id == rb.ReturId && r.PembelianId == pembelianId))
            .GroupBy(rb => rb.PembelianBarisId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

    /// <summary>Menggabungkan baris kembar dan membuang yang kuantitasnya nol.</summary>
    private static List<(Guid BarisId, decimal Qty)> Bersihkan(List<BarisReturRequest>? baris)
    {
        if (baris is null || baris.Count == 0)
            throw new InvalidOperationException("Belum ada barang yang dipilih untuk diretur.");

        if (baris.Any(b => b.Qty < 0))
            throw new InvalidOperationException("Kuantitas retur tidak boleh kurang dari nol.");

        var hasil = baris
            .GroupBy(b => b.BarisId)
            .Select(g => (BarisId: g.Key, Qty: g.Sum(x => x.Qty)))
            .Where(x => x.Qty > 0)
            .ToList();

        if (hasil.Count == 0)
            throw new InvalidOperationException("Belum ada barang yang dipilih untuk diretur.");

        return hasil;
    }

    public static ReturPenjualanDto KeDto(ReturPenjualan r) => new(
        r.Id, r.Nomor, r.Penjualan?.Nomor ?? "-", r.Waktu, r.Penjualan?.Pelanggan?.Nama,
        r.Alasan, r.Total, r.LabaKoreksi, r.MengurangiPiutang, r.DikembalikanTunai,
        r.Baris.Select(b => new BarisReturDto(b.Produk?.Nama ?? "-", b.SatuanNama, b.Qty,
            b.HargaSatuan, b.Subtotal)).ToList());

    public static ReturPembelianDto KeDto(ReturPembelian r) => new(
        r.Id, r.Nomor, r.Pembelian?.Nomor ?? "-", r.Pemasok?.Nama ?? "-", r.Tanggal,
        r.Alasan, r.Total, r.MengurangiHutang,
        r.Baris.Select(b => new BarisReturDto(b.Produk?.Nama ?? "-", b.SatuanNama, b.Qty,
            b.HargaSatuan, b.Subtotal)).ToList());
}
