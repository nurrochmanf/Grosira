using Grosira.Api.Data;
using Grosira.Api.Domain;
using Grosira.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Grosira.Api.Services;

/// <summary>
/// Serah terima kas. Satu shift menjawab satu pertanyaan: uang yang ada di laci
/// sekarang cocok atau tidak dengan yang seharusnya ada.
///
/// Kas yang seharusnya ada = modal awal + penjualan tunai + pelunasan piutang tunai
/// + kas masuk lain − uang yang dikembalikan karena retur − kas keluar lain.
/// QRIS, transfer, dan penjualan tempo tidak pernah masuk laci, jadi tidak ikut
/// dihitung.
/// </summary>
public class LayananShift
{
    private readonly GrosiraDbContext _db;
    private readonly LayananPenomoran _nomor;

    public LayananShift(GrosiraDbContext db, LayananPenomoran nomor) => (_db, _nomor) = (db, nomor);

    /// <summary>Shift yang sedang terbuka milik seorang pengguna, bila ada.</summary>
    public Task<ShiftKasir?> AktifAsync(Guid penggunaId, CancellationToken ct = default)
        => _db.ShiftKasir.Include(s => s.Pengguna)
              .FirstOrDefaultAsync(s => s.PenggunaId == penggunaId && s.Status == "Terbuka", ct);

    public async Task<ShiftKasir> BukaAsync(Guid cabangId, Guid penggunaId, BukaShiftRequest req,
        CancellationToken ct = default)
    {
        if (req.ModalAwal < 0)
            throw new InvalidOperationException("Modal awal tidak boleh kurang dari nol.");

        if (await AktifAsync(penggunaId, ct) is not null)
            throw new InvalidOperationException(
                "Masih ada shift yang terbuka. Tutup shift itu dulu sebelum membuka yang baru.");

        var shift = new ShiftKasir
        {
            Id = Guid.NewGuid(),
            Nomor = await _nomor.BerikutnyaAsync("SK", ct),
            CabangId = cabangId,
            PenggunaId = penggunaId,
            DibukaPada = DateTimeOffset.UtcNow,
            ModalAwal = req.ModalAwal,
            CatatanBuka = req.Catatan,
            Status = "Terbuka"
        };

        _db.ShiftKasir.Add(shift);
        await _db.SaveChangesAsync(ct);

        return await _db.ShiftKasir.Include(s => s.Pengguna).FirstAsync(s => s.Id == shift.Id, ct);
    }

    /// <summary>
    /// Menutup shift. Angka penutupan disimpan sebagai cuplikan tetap, sehingga
    /// rekap kas semalam tidak ikut berubah bila nota lama diretur besok.
    /// </summary>
    public async Task<ShiftKasir> TutupAsync(ShiftKasir shift, Guid ditutupOleh, TutupShiftRequest req,
        CancellationToken ct = default)
    {
        if (shift.Status == "Ditutup")
            throw new InvalidOperationException($"Shift {shift.Nomor} sudah ditutup sebelumnya.");
        if (req.KasFisik < 0)
            throw new InvalidOperationException("Hasil hitungan kas tidak boleh kurang dari nol.");

        var h = await HitungAsync(shift, ct);

        shift.DitutupPada = DateTimeOffset.UtcNow;
        shift.JumlahNota = h.JumlahNota;
        shift.PenjualanTunai = h.PenjualanTunai;
        shift.PenjualanNontunai = h.PenjualanNontunai;
        shift.PenjualanTempo = h.PenjualanTempo;
        shift.SetoranPiutang = h.SetoranPiutang;
        shift.ReturTunai = h.ReturTunai;
        shift.KasMasuk = h.KasMasuk;
        shift.KasKeluar = h.KasKeluar;
        shift.KasSistem = h.KasSistem;
        shift.KasFisik = req.KasFisik;
        shift.Selisih = req.KasFisik - h.KasSistem;
        shift.CatatanTutup = req.Catatan;
        shift.DitutupOleh = ditutupOleh;
        shift.Status = "Ditutup";

        await _db.SaveChangesAsync(ct);
        return shift;
    }

    public record HasilHitung(int JumlahNota, decimal PenjualanTunai, decimal PenjualanNontunai,
        decimal PenjualanTempo, decimal SetoranPiutang, decimal ReturTunai,
        decimal KasMasuk, decimal KasKeluar, decimal KasSistem);

    /// <summary>
    /// Menghitung pergerakan kas sepanjang shift. Untuk shift yang sudah ditutup,
    /// angka cuplikan yang tersimpan dipakai apa adanya.
    /// </summary>
    public async Task<HasilHitung> HitungAsync(ShiftKasir shift, CancellationToken ct = default)
    {
        if (shift.Status == "Ditutup")
            return new HasilHitung(shift.JumlahNota, shift.PenjualanTunai, shift.PenjualanNontunai,
                shift.PenjualanTempo, shift.SetoranPiutang, shift.ReturTunai,
                shift.KasMasuk, shift.KasKeluar, shift.KasSistem ?? 0);

        var mulai = shift.DibukaPada;
        var akhir = shift.DitutupPada ?? DateTimeOffset.UtcNow;

        // Nota tanpa shift_id ikut dihitung selama dibuat kasir yang sama di rentang
        // waktu ini — supaya kasir yang lupa membuka shift tidak membuat uangnya hilang
        // dari perhitungan.
        var nota = await _db.Penjualan.AsNoTracking()
            .Where(p => p.CabangId == shift.CabangId && p.KasirId == shift.PenggunaId
                        && p.Status == "Selesai" && p.Waktu >= mulai && p.Waktu < akhir
                        && (p.ShiftId == shift.Id || p.ShiftId == null))
            .Select(p => new { p.MetodeBayar, p.Total })
            .ToListAsync(ct);

        var setoran = await _db.PiutangPembayaran.AsNoTracking()
            .Where(b => b.DicatatOleh == shift.PenggunaId && b.Metode == "Tunai"
                        && b.DibuatPada >= mulai && b.DibuatPada < akhir)
            .SumAsync(b => (decimal?)b.Jumlah, ct) ?? 0;

        var returTunai = await _db.ReturPenjualan.AsNoTracking()
            .Where(r => r.CabangId == shift.CabangId && r.DibuatOleh == shift.PenggunaId
                        && r.Waktu >= mulai && r.Waktu < akhir)
            .SumAsync(r => (decimal?)r.DikembalikanTunai, ct) ?? 0;

        // Uang keluar-masuk laci di luar penjualan: beli galon, kasbon, setoran.
        // Diperlakukan sama seperti nota — mutasi tanpa shift tetap ikut terhitung
        // selama dicatat pengguna yang sama di rentang waktu ini.
        var mutasi = await _db.KasMutasi.AsNoTracking()
            .Where(m => m.CabangId == shift.CabangId && m.DicatatOleh == shift.PenggunaId
                        && m.Waktu >= mulai && m.Waktu < akhir
                        && (m.ShiftId == shift.Id || m.ShiftId == null))
            .Select(m => new { m.Jenis, m.Jumlah })
            .ToListAsync(ct);

        var tunai = nota.Where(n => n.MetodeBayar == "Tunai").Sum(n => n.Total);
        var nontunai = nota.Where(n => n.MetodeBayar is "QRIS" or "Transfer").Sum(n => n.Total);
        var tempo = nota.Where(n => n.MetodeBayar == "Tempo").Sum(n => n.Total);
        var kasMasuk = mutasi.Where(m => m.Jenis == "Masuk").Sum(m => m.Jumlah);
        var kasKeluar = mutasi.Where(m => m.Jenis == "Keluar").Sum(m => m.Jumlah);

        return new HasilHitung(nota.Count, tunai, nontunai, tempo, setoran, returTunai,
            kasMasuk, kasKeluar,
            shift.ModalAwal + tunai + setoran + kasMasuk - returTunai - kasKeluar);
    }

    public async Task<RingkasanShiftDto> KeDtoAsync(ShiftKasir s, CancellationToken ct = default)
    {
        var h = await HitungAsync(s, ct);
        return new RingkasanShiftDto(
            s.Id, s.Nomor, s.Pengguna?.Nama ?? "-", s.DibukaPada, s.DitutupPada, s.Status, s.ModalAwal,
            h.JumlahNota, h.PenjualanTunai, h.PenjualanNontunai, h.PenjualanTempo,
            h.SetoranPiutang, h.ReturTunai, h.KasMasuk, h.KasKeluar,
            h.KasSistem, s.KasFisik, s.Selisih,
            s.CatatanBuka, s.CatatanTutup);
    }
}
