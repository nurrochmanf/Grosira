using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Prinsip "satu input, empat pembaruan": satu transaksi kasir langsung
/// memperbarui stok, piutang, laba, dan laporan dalam satu transaksi basis data.
/// </summary>
public class LayananPenjualan
{
    private readonly GrosiraDbContext _db;
    private readonly LayananStok _stok;
    private readonly LayananHarga _harga;
    private readonly LayananPenomoran _nomor;
    private readonly LayananShift _shift;

    public LayananPenjualan(GrosiraDbContext db, LayananStok stok, LayananHarga harga,
        LayananPenomoran nomor, LayananShift shift)
        => (_db, _stok, _harga, _nomor, _shift) = (db, stok, harga, nomor, shift);

    public async Task<Penjualan> BuatAsync(BuatPenjualanRequest req, Guid cabangId, Guid kasirId,
        CancellationToken ct = default)
    {
        if (req.Baris is null || req.Baris.Count == 0)
            throw new InvalidOperationException("Nota kosong. Tambahkan minimal satu barang.");

        // Nota yang sama pernah dikirim (mis. antrean offline terkirim dua kali) -> kembalikan yang lama.
        if (!string.IsNullOrWhiteSpace(req.IdempotencyKey))
        {
            var lama = await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
                .Include(p => p.Pelanggan).Include(p => p.Kasir)
                .FirstOrDefaultAsync(p => p.IdempotencyKey == req.IdempotencyKey, ct);
            if (lama is not null) return lama;
        }

        if (req.MetodeBayar == "Tempo" && req.PelangganId is null)
            throw new InvalidOperationException("Penjualan tempo harus memilih pelanggan.");

        // Nota menempel ke shift yang sedang dipegang kasir. Bila kasir belum
        // membuka shift, nota tetap tersimpan tanpa shift — penjualan tidak boleh
        // terhalang oleh urusan administrasi kas.
        var shiftAktif = await _shift.AktifAsync(kasirId, ct);

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        var penjualan = new Penjualan
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("NJ", ct),
            CabangId = cabangId,
            PelangganId = req.PelangganId,
            KasirId = kasirId,
            Waktu = req.WaktuPerangkat ?? DateTimeOffset.UtcNow,
            MetodeBayar = req.MetodeBayar,
            Diskon = req.Diskon,
            Dibayar = req.Dibayar,
            IdempotencyKey = req.IdempotencyKey,
            ShiftId = shiftAktif?.Id,
            DibuatPada = DateTimeOffset.UtcNow,
            Status = "Selesai"
        };

        decimal subtotal = 0, hppTotal = 0;

        foreach (var b in req.Baris)
        {
            if (b.Qty <= 0) throw new InvalidOperationException("Kuantitas harus lebih besar dari nol.");

            var produk = await _db.Produk.Include(p => p.Satuan)
                .FirstOrDefaultAsync(p => p.Id == b.ProdukId, ct)
                ?? throw new InvalidOperationException("Produk tidak ditemukan.");

            var satuan = produk.Satuan.FirstOrDefault(s => s.Nama == b.SatuanNama);
            var faktor = satuan?.Faktor ?? 1m;
            var qtyDasar = b.Qty * faktor;

            decimal hargaSatuan;
            string sumber;

            if (b.HargaSatuanManual is decimal manual)
            {
                var hargaDasarManual = faktor == 0 ? manual : manual / faktor;
                if (!await _harga.HargaManualDiizinkanAsync(produk.Id, hargaDasarManual, ct))
                    throw new InvalidOperationException(
                        $"Harga {produk.Nama} di bawah harga minimum " +
                        $"({produk.HargaMinimum:N0} per {produk.SatuanDasar}).");
                hargaSatuan = manual;
                sumber = "Manual";
            }
            else
            {
                var hasil = await _harga.HitungAsync(produk.Id, qtyDasar, req.PelangganId, faktor,
                    satuan?.Id, ct);
                hargaSatuan = hasil.HargaSatuan;
                sumber = hasil.Sumber;
            }

            var barisSubtotal = Math.Round(hargaSatuan * b.Qty - b.DiskonBaris, 2, MidpointRounding.AwayFromZero);

            var hpp = await _stok.KeluarAsync(cabangId, produk.Id, qtyDasar, "Penjualan",
                penjualan.Id, penjualan.Nomor, izinkanMinus: false, ct: ct);

            var hppBaris = Math.Round(hpp * qtyDasar, 2, MidpointRounding.AwayFromZero);

            penjualan.Baris.Add(new PenjualanBaris
            {
                Id = Guid.NewGuid(),
                PenjualanId = penjualan.Id,
                ProdukId = produk.Id,
                SatuanNama = b.SatuanNama,
                Faktor = faktor,
                Qty = b.Qty,
                QtyDasar = qtyDasar,
                HargaSatuan = hargaSatuan,
                DiskonBaris = b.DiskonBaris,
                Subtotal = barisSubtotal,
                HppDasar = hpp,
                LabaKotor = barisSubtotal - hppBaris,
                SumberHarga = sumber
            });

            subtotal += barisSubtotal;
            hppTotal += hppBaris;
        }

        penjualan.Subtotal = subtotal;
        penjualan.Total = Math.Round(subtotal - req.Diskon, 2, MidpointRounding.AwayFromZero);
        penjualan.HppTotal = hppTotal;
        penjualan.LabaKotor = penjualan.Total - hppTotal;

        if (req.MetodeBayar == "Tempo")
        {
            var pelanggan = await _db.Pelanggan.FirstAsync(p => p.Id == req.PelangganId!.Value, ct);

            var sisaPiutang = await _db.Piutang
                .Where(p => p.PelangganId == pelanggan.Id && p.Status == "Terbuka")
                .SumAsync(p => p.Jumlah - p.Terbayar, ct);

            if (pelanggan.LimitKredit > 0 && sisaPiutang + penjualan.Total > pelanggan.LimitKredit)
                throw new InvalidOperationException(
                    $"Limit kredit {pelanggan.Nama} terlampaui. " +
                    $"Sisa limit Rp {(pelanggan.LimitKredit - sisaPiutang):N0}, nota ini Rp {penjualan.Total:N0}.");

            var tanggal = DateOnly.FromDateTime(penjualan.Waktu.LocalDateTime);
            penjualan.JatuhTempo = tanggal.AddDays(pelanggan.TempoHari);
            penjualan.Dibayar = 0;
            penjualan.Kembalian = 0;

            _db.Piutang.Add(new Piutang
            {
                Id = Guid.NewGuid(),
                PelangganId = pelanggan.Id,
                PenjualanId = penjualan.Id,
                Tanggal = tanggal,
                JatuhTempo = penjualan.JatuhTempo.Value,
                Jumlah = penjualan.Total,
                Terbayar = 0,
                Status = "Terbuka"
            });
        }
        else
        {
            if (req.Dibayar < penjualan.Total)
                throw new InvalidOperationException(
                    $"Pembayaran kurang Rp {(penjualan.Total - req.Dibayar):N0}.");
            penjualan.Kembalian = req.Dibayar - penjualan.Total;
        }

        _db.Penjualan.Add(penjualan);
        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pelanggan).Include(p => p.Kasir)
            .FirstAsync(p => p.Id == penjualan.Id, ct);
    }

    /// <summary>
    /// Membatalkan nota: barang kembali ke stok, piutangnya dihapuskan, dan nota
    /// ditandai batal beserta alasan serta siapa yang membatalkan.
    ///
    /// Berbeda dari retur. Retur berarti barang benar-benar kembali ke rak dan
    /// tercatat sebagai nilai yang kembali; pembatalan berarti transaksinya tidak
    /// pernah terjadi, jadi tidak boleh muncul di laporan retur. Karena itu nota
    /// yang sudah pernah diretur tidak bisa dibatalkan — retur itu sudah menjadi
    /// kejadian tersendiri yang harus ditelusuri, bukan dihapus.
    /// </summary>
    public async Task<Penjualan> BatalkanAsync(Guid penjualanId, Guid cabangId, Guid olehId,
        string alasan, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(alasan))
            throw new InvalidOperationException(
                "Alasan pembatalan wajib diisi — pembatalan adalah titik yang paling perlu ditelusuri.");

        var penjualan = await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .FirstOrDefaultAsync(p => p.Id == penjualanId && p.CabangId == cabangId, ct)
            ?? throw new InvalidOperationException("Nota tidak ditemukan di cabang ini.");

        if (penjualan.Status == "Batal")
            throw new InvalidOperationException($"Nota {penjualan.Nomor} sudah dibatalkan sebelumnya.");

        if (await _db.ReturPenjualan.AnyAsync(r => r.PenjualanId == penjualan.Id, ct))
            throw new InvalidOperationException(
                $"Nota {penjualan.Nomor} sudah pernah diretur, jadi tidak bisa dibatalkan. " +
                "Pembatalan dipakai untuk nota yang salah dicatat, bukan untuk membatalkan retur.");

        var piutang = await _db.Piutang
            .FirstOrDefaultAsync(p => p.PenjualanId == penjualan.Id && p.Status != "Batal", ct);

        // Uang yang sudah masuk tidak bisa dianggap tidak pernah ada. Kalau
        // pelanggan sudah membayar sebagian, koreksinya lewat retur, bukan pembatalan.
        if (piutang is not null && piutang.Terbayar > 0)
            throw new InvalidOperationException(
                $"Piutang nota {penjualan.Nomor} sudah dibayar Rp {piutang.Terbayar:N0}. " +
                "Nota yang pembayarannya sudah masuk tidak bisa dibatalkan.");

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var b in penjualan.Baris)
        {
            // Dicatat sebagai penyesuaian, bukan retur, supaya kartu stok
            // membedakan "barang kembali" dari "nota ini tidak pernah ada".
            await _stok.MasukAsync(penjualan.CabangId, b.ProdukId, b.QtyDasar, b.HppDasar,
                "Penyesuaian", penjualan.Id, penjualan.Nomor,
                $"Pembatalan nota {penjualan.Nomor}", ct);
        }

        if (piutang is not null) piutang.Status = "Batal";

        penjualan.Status = "Batal";
        penjualan.AlasanBatal = alasan.Trim();
        penjualan.DibatalkanOleh = olehId;
        penjualan.DibatalkanPada = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);

        return await _db.Penjualan.Include(p => p.Baris).ThenInclude(b => b.Produk)
            .Include(p => p.Pelanggan).Include(p => p.Kasir)
            .FirstAsync(p => p.Id == penjualan.Id, ct);
    }

    public static PenjualanDto KeDto(Penjualan p) => new(
        p.Id, p.Nomor, p.Waktu, p.Pelanggan?.Nama, p.Kasir?.Nama ?? "-", p.MetodeBayar,
        p.Subtotal, p.Diskon, p.Total, p.Dibayar, p.Kembalian, p.LabaKotor, p.JatuhTempo,
        p.Baris.Select(b => new BarisPenjualanDto(
            b.Produk?.Nama ?? "-", b.SatuanNama, b.Qty, b.HargaSatuan,
            b.DiskonBaris, b.Subtotal, b.LabaKotor, b.SumberHarga)).ToList(),
        p.Status, p.AlasanBatal);
}
