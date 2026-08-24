using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Pesanan pembelian dari sisi yang berubah-ubah: isinya masih boleh
/// diperbaiki selama barangnya belum datang, boleh dibatalkan, dan boleh
/// diterima bertahap.
///
/// Pemasok grosir rutin mengirim kurang dari yang dipesan. Karena itu
/// penerimaan dicatat sebagai dokumen tersendiri: satu pesanan bisa
/// melahirkan beberapa penerimaan, dan tiap penerimaan melahirkan hutangnya
/// sendiri dengan jatuh tempo terhitung dari tanggal barang itu tiba —
/// bukan dari tanggal pesanan dibuat. Kewajiban bayar mengikuti barang yang
/// benar-benar ada di gudang, bukan barang yang dijanjikan.
/// </summary>
public class LayananPembelian
{
    private readonly GrosiraDbContext _db;
    private readonly LayananStok _stok;
    private readonly LayananPenomoran _nomor;

    public LayananPembelian(GrosiraDbContext db, LayananStok stok, LayananPenomoran nomor)
        => (_db, _stok, _nomor) = (db, stok, nomor);

    // ------------------------------------------------------------
    // Mengubah pesanan
    // ------------------------------------------------------------

    /// <summary>
    /// Mengganti isi pesanan. Hanya boleh selama belum ada satu pun barang
    /// yang diterima: begitu barang masuk, isinya sudah menjadi bagian dari
    /// kartu stok dan hutang, sehingga mengubahnya berarti mengubah sejarah.
    /// </summary>
    public async Task<Pembelian> UbahAsync(Guid id, UbahPembelianRequest req, Guid cabangId,
        CancellationToken ct = default)
    {
        if (req.Baris is null || req.Baris.Count == 0)
            throw new InvalidOperationException("Pesanan kosong. Tambahkan minimal satu barang.");

        var pembelian = await _db.Pembelian.Include(p => p.Baris)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Pesanan pembelian tidak ditemukan di cabang ini.");

        await PastikanBelumTersentuhAsync(pembelian, "diubah", ct);

        var pemasok = await _db.Pemasok.FirstOrDefaultAsync(p => p.Id == req.PemasokId, ct)
            ?? throw new InvalidOperationException("Pemasok tidak ditemukan.");

        var tanggal = req.Tanggal ?? pembelian.Tanggal;

        pembelian.PemasokId = req.PemasokId;
        pembelian.Tanggal = tanggal;
        pembelian.JatuhTempo = tanggal.AddDays(pemasok.TempoHari);
        pembelian.Catatan = req.Catatan;

        // Baris lama dihapus lewat DbSet dan koleksi navigasinya sengaja tidak
        // ikut dikosongkan: mengosongkannya memicu penyelarasan relasi EF yang
        // mengubah baris "akan dihapus" menjadi "akan diperbarui", lalu gagal
        // karena barisnya memang sudah tidak ada.
        _db.PembelianBaris.RemoveRange(pembelian.Baris);

        var (baris, total) = await SusunBarisAsync(pembelian.Id, req.Baris, ct);
        _db.PembelianBaris.AddRange(baris);
        pembelian.Total = total;

        await _db.SaveChangesAsync(ct);
        return pembelian;
    }

    /// <summary>
    /// Membatalkan pesanan yang tidak jadi. Sama seperti pembatalan nota,
    /// alasannya wajib: pesanan batal adalah titik yang paling sering
    /// ditanyakan kembali saat menghitung ulang kebutuhan barang.
    /// </summary>
    public async Task<Pembelian> BatalkanAsync(Guid id, Guid cabangId, Guid olehId, string alasan,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(alasan))
            throw new InvalidOperationException("Alasan pembatalan pesanan wajib diisi.");

        var pembelian = await _db.Pembelian.Include(p => p.Baris)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Pesanan pembelian tidak ditemukan di cabang ini.");

        await PastikanBelumTersentuhAsync(pembelian, "dibatalkan", ct);

        pembelian.Status = "Batal";
        pembelian.AlasanBatal = alasan.Trim();
        pembelian.DibatalkanOleh = olehId;
        pembelian.DibatalkanPada = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return pembelian;
    }

    // ------------------------------------------------------------
    // Penerimaan barang
    // ------------------------------------------------------------

    /// <summary>
    /// Mencatat satu kedatangan barang: stok bertambah, harga pokok rata-rata
    /// diperbarui, dan hutang atas barang yang tiba tercatat — semuanya dalam
    /// satu transaksi basis data.
    /// </summary>
    public async Task<Penerimaan> TerimaAsync(Guid id, TerimaPembelianRequest req, Guid cabangId,
        Guid olehId, CancellationToken ct = default)
    {
        var diminta = (req.Baris ?? new List<BarisTerimaRequest>())
            .Where(b => b.Qty > 0).ToList();

        if (diminta.Count == 0)
            throw new InvalidOperationException(
                "Tidak ada barang yang ditandai diterima. Isi kuantitas yang benar-benar datang.");

        var pembelian = await _db.Pembelian.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pemasok)
            .FirstOrDefaultAsync(p => p.Id == id && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Pesanan pembelian tidak ditemukan di cabang ini.");

        if (pembelian.Status == "Batal")
            throw new InvalidOperationException(
                $"Pesanan {pembelian.Nomor} sudah dibatalkan, jadi barangnya tidak bisa diterima.");

        if (pembelian.Status == "Diterima")
            throw new InvalidOperationException(
                $"Seluruh barang pada {pembelian.Nomor} sudah diterima sebelumnya.");

        var tanggal = req.Tanggal ?? DateOnly.FromDateTime(DateTime.Today);

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        var penerimaan = new Penerimaan
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("PN", ct),
            CabangId = cabangId,
            PembelianId = pembelian.Id,
            Tanggal = tanggal,
            NomorSuratJalan = string.IsNullOrWhiteSpace(req.NomorSuratJalan) ? null : req.NomorSuratJalan.Trim(),
            Catatan = req.Catatan,
            DibuatOleh = olehId,
            DibuatPada = DateTimeOffset.UtcNow
        };

        decimal total = 0;

        foreach (var b in diminta)
        {
            var asal = pembelian.Baris.FirstOrDefault(x => x.Id == b.BarisId)
                ?? throw new InvalidOperationException("Baris yang diterima bukan bagian dari pesanan ini.");

            var sisa = asal.Qty - asal.QtyDiterima;
            if (b.Qty > sisa)
                throw new InvalidOperationException(
                    $"{asal.Produk?.Nama} hanya menyisakan {sisa:0.###} {asal.SatuanNama} yang belum diterima, " +
                    $"sedangkan yang ditandai datang {b.Qty:0.###} {asal.SatuanNama}. " +
                    "Kelebihan kiriman dicatat sebagai pesanan baru, supaya harga dan tagihannya jelas.");

            var qtyDasar = b.Qty * asal.Faktor;
            var subtotal = Math.Round(asal.HargaSatuan * b.Qty, 2, MidpointRounding.AwayFromZero);
            var hargaPokokDasar = asal.Faktor == 0 ? asal.HargaSatuan : asal.HargaSatuan / asal.Faktor;

            await _stok.MasukAsync(cabangId, asal.ProdukId, qtyDasar, hargaPokokDasar,
                "Pembelian", penerimaan.Id, penerimaan.Nomor,
                $"Penerimaan atas {pembelian.Nomor}", ct);

            asal.QtyDiterima += b.Qty;
            asal.QtyDasarDiterima += qtyDasar;

            // Batch dan kedaluwarsa diambil dari kiriman yang datang, bukan dari
            // pesanan: yang benar adalah yang tertera di barangnya.
            if (!string.IsNullOrWhiteSpace(b.BatchKode)) asal.BatchKode = b.BatchKode;
            if (b.Kedaluwarsa is not null) asal.Kedaluwarsa = b.Kedaluwarsa;

            penerimaan.Baris.Add(new PenerimaanBaris
            {
                Id = Guid.NewGuid(),
                PenerimaanId = penerimaan.Id,
                PembelianBarisId = asal.Id,
                ProdukId = asal.ProdukId,
                SatuanNama = asal.SatuanNama,
                Faktor = asal.Faktor,
                Qty = b.Qty,
                QtyDasar = qtyDasar,
                HargaSatuan = asal.HargaSatuan,
                Subtotal = subtotal,
                BatchKode = b.BatchKode ?? asal.BatchKode,
                Kedaluwarsa = b.Kedaluwarsa ?? asal.Kedaluwarsa
            });

            total += subtotal;
        }

        penerimaan.Total = total;

        // Hutang lahir per kedatangan. Tempo dihitung dari tanggal barang tiba,
        // karena itulah saat kewajiban bayarnya benar-benar mulai berjalan.
        _db.Hutang.Add(new Hutang
        {
            Id = Guid.NewGuid(),
            PemasokId = pembelian.PemasokId,
            PembelianId = pembelian.Id,
            PenerimaanId = penerimaan.Id,
            Tanggal = tanggal,
            JatuhTempo = tanggal.AddDays(pembelian.Pemasok?.TempoHari ?? 0),
            Jumlah = total,
            Terbayar = 0,
            Status = "Terbuka"
        });

        pembelian.Status = pembelian.Baris.All(x => x.QtyDiterima >= x.Qty) ? "Diterima" : "Sebagian";

        _db.Penerimaan.Add(penerimaan);
        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return await _db.Penerimaan.AsNoTracking()
            .Include(p => p.Pembelian).ThenInclude(x => x!.Pemasok)
            .Include(p => p.Baris).ThenInclude(x => x.Produk)
            .FirstAsync(p => p.Id == penerimaan.Id, ct);
    }

    // ------------------------------------------------------------
    // Pembantu
    // ------------------------------------------------------------

    /// <summary>
    /// Menyusun baris pesanan beserta totalnya. Barisnya dikembalikan, bukan
    /// langsung dipasang, supaya pemanggil bebas menentukan cara memasukkannya
    /// ke basis data — lewat koleksi induk saat pesanan baru, atau lewat DbSet
    /// saat isinya diganti.
    /// </summary>
    public async Task<(List<PembelianBaris> Baris, decimal Total)> SusunBarisAsync(
        Guid pembelianId, List<BarisPembelianRequest> baris, CancellationToken ct = default)
    {
        var hasil = new List<PembelianBaris>();
        decimal total = 0;

        foreach (var b in baris)
        {
            if (b.Qty <= 0)
                throw new InvalidOperationException("Kuantitas pesanan harus lebih besar dari nol.");

            var faktor = await _db.ProdukSatuan.AsNoTracking()
                .Where(s => s.ProdukId == b.ProdukId && s.Nama == b.SatuanNama)
                .Select(s => (decimal?)s.Faktor).FirstOrDefaultAsync(ct) ?? 1m;

            var subtotal = Math.Round(b.Qty * b.HargaSatuan, 2, MidpointRounding.AwayFromZero);

            hasil.Add(new PembelianBaris
            {
                Id = Guid.NewGuid(),
                PembelianId = pembelianId,
                ProdukId = b.ProdukId,
                SatuanNama = b.SatuanNama,
                Faktor = faktor,
                Qty = b.Qty,
                QtyDasar = b.Qty * faktor,
                HargaSatuan = b.HargaSatuan,
                Subtotal = subtotal,
                BatchKode = b.BatchKode,
                Kedaluwarsa = b.Kedaluwarsa
            });

            total += subtotal;
        }

        return (hasil, total);
    }

    private async Task PastikanBelumTersentuhAsync(Pembelian pembelian, string tindakan,
        CancellationToken ct)
    {
        if (pembelian.Status == "Batal")
            throw new InvalidOperationException($"Pesanan {pembelian.Nomor} sudah dibatalkan.");

        var adaPenerimaan = await _db.Penerimaan.AnyAsync(p => p.PembelianId == pembelian.Id, ct);

        if (adaPenerimaan || pembelian.Baris.Any(b => b.QtyDiterima > 0))
            throw new InvalidOperationException(
                $"Pesanan {pembelian.Nomor} sudah ada barang yang diterima, jadi tidak bisa {tindakan}. " +
                "Kelebihan atau kekurangan barang yang sudah masuk dikoreksi lewat retur pembelian.");
    }

    // ------------------------------------------------------------
    // Pemetaan
    // ------------------------------------------------------------

    public static BarisPembelianDto KeBarisDto(PembelianBaris b) => new(
        b.Id, b.ProdukId, b.Produk?.Nama ?? "-", b.SatuanNama, b.Faktor,
        b.Qty, b.QtyDiterima, Math.Max(0, b.Qty - b.QtyDiterima),
        b.HargaSatuan, b.Subtotal, b.BatchKode, b.Kedaluwarsa);

    public static PenerimaanDto KeDto(Penerimaan p) => new(
        p.Id, p.Nomor, p.Pembelian?.Nomor ?? "-", p.Pembelian?.Pemasok?.Nama ?? "-",
        p.Tanggal, p.NomorSuratJalan, p.Total, p.Catatan,
        p.Baris.Select(b => new BarisPenerimaanDto(
            b.Produk?.Nama ?? "-", b.SatuanNama, b.Qty, b.HargaSatuan, b.Subtotal)).ToList());
}
