import { useEffect, useState } from 'react'
import { api, rupiah, angka, waktu, ambilPengguna } from '../lib/api'

/**
 * Serah terima kas. Satu layar menjawab satu pertanyaan: uang di laci
 * cocok atau tidak dengan yang seharusnya ada.
 */
export default function Shift() {
  const pengguna = ambilPengguna()
  const penyelia = pengguna?.peran === 'Pemilik' || pengguna?.peran === 'Admin'

  const [aktif, setAktif] = useState(null)
  const [riwayat, setRiwayat] = useState([])
  const [modalAwal, setModalAwal] = useState('')
  const [catatanBuka, setCatatanBuka] = useState('')
  const [kasFisik, setKasFisik] = useState('')
  const [catatanTutup, setCatatanTutup] = useState('')
  const [bukaTutup, setBukaTutup] = useState(false)
  const [detail, setDetail] = useState(null)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  // Mutasi kas di luar penjualan
  const [mutasi, setMutasi] = useState([])
  const [bukaKas, setBukaKas] = useState(false)
  const [kasJenis, setKasJenis] = useState('Keluar')
  const [kasKategori, setKasKategori] = useState('Operasional')
  const [kasJumlah, setKasJumlah] = useState('')
  const [kasKeterangan, setKasKeterangan] = useState('')

  const KATEGORI = ['Operasional', 'Kasbon', 'Setoran', 'Modal', 'Lainnya']

  async function muat() {
    try {
      const [a, r] = await Promise.all([api('/api/shift/aktif'), api('/api/shift?batas=50')])
      setAktif(a)
      setRiwayat(r)
      setMutasi(a ? await api(`/api/kas?shiftId=${a.id}`) : [])
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function catatKas() {
    setGalat(null)
    try {
      const m = await api('/api/kas', {
        method: 'POST',
        body: {
          jenis: kasJenis,
          kategori: kasKategori,
          jumlah: Number(kasJumlah || 0),
          keterangan: kasKeterangan
        }
      })
      setPesan(
        `${m.nomor}: kas ${m.jenis.toLowerCase()} ${rupiah(m.jumlah)} tercatat (${m.kategori}).`
      )
      setBukaKas(false)
      setKasJumlah('')
      setKasKeterangan('')
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
  }, [])

  async function bukaShift() {
    setGalat(null)
    try {
      const s = await api('/api/shift/buka', {
        method: 'POST',
        body: { modalAwal: Number(modalAwal || 0), catatan: catatanBuka || null }
      })
      setPesan(`Shift ${s.nomor} dibuka dengan modal ${rupiah(s.modalAwal)}.`)
      setModalAwal('')
      setCatatanBuka('')
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function tutupShift() {
    setGalat(null)
    try {
      const s = await api(`/api/shift/${aktif.id}/tutup`, {
        method: 'POST',
        body: { kasFisik: Number(kasFisik || 0), catatan: catatanTutup || null }
      })
      setPesan(
        s.selisih === 0
          ? `Shift ${s.nomor} ditutup dan kas cocok.`
          : `Shift ${s.nomor} ditutup dengan selisih ${rupiah(s.selisih)}.`
      )
      setBukaTutup(false)
      setKasFisik('')
      setCatatanTutup('')
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  // Selisih ditampilkan sambil kasir mengetik, supaya salah hitung ketahuan
  // sebelum shift benar-benar ditutup.
  const selisihPratinjau = kasFisik === '' ? null : Number(kasFisik) - (aktif?.kasSistem || 0)

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Shift kasir</h1>
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      {!aktif ? (
        <div className="kartu p-4 mb-4">
          <h2 className="h6 mb-1">Belum ada shift terbuka</h2>
          <p className="small text-secondary">
            Hitung uang yang ada di laci sebagai modal awal, lalu buka shift. Nota yang
            kamu simpan setelah ini akan ikut terhitung saat serah terima.
          </p>
          <div className="row g-2 align-items-end" style={{ maxWidth: 640 }}>
            <div className="col-12 col-sm-4">
              <label className="form-label small fw-semibold">Modal awal laci</label>
              <input
                type="number"
                className="form-control angka"
                value={modalAwal}
                onChange={(e) => setModalAwal(e.target.value)}
                placeholder="0"
              />
            </div>
            <div className="col-12 col-sm-5">
              <label className="form-label small fw-semibold">Catatan (opsional)</label>
              <input
                className="form-control"
                value={catatanBuka}
                onChange={(e) => setCatatanBuka(e.target.value)}
              />
            </div>
            <div className="col-auto">
              <button className="btn btn-oranye" onClick={bukaShift} disabled={modalAwal === ''}>
                Buka shift
              </button>
            </div>
          </div>
        </div>
      ) : (
        <div className="kartu p-4 mb-4">
          <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
            <div>
              <h2 className="h6 mb-0">
                Shift {aktif.nomor} · {aktif.kasir}
              </h2>
              <div className="small text-secondary">Dibuka {waktu(aktif.dibukaPada)}</div>
            </div>
            <span className="badge text-bg-success ms-auto">Terbuka</span>
          </div>

          <div className="row g-3 mb-3">
            {[
              ['Modal awal', aktif.modalAwal],
              ['Penjualan tunai', aktif.penjualanTunai],
              ['Pelunasan piutang tunai', aktif.setoranPiutang],
              ['Kas masuk lain', aktif.kasMasuk],
              ['Dikembalikan (retur)', -aktif.returTunai],
              ['Kas keluar lain', -aktif.kasKeluar],
              ['Kas seharusnya', aktif.kasSistem]
            ].map(([label, nilai], i, arr) => (
              <div className="col-6 col-lg" key={label}>
                <div className={`kartu kartu-angka p-3 h-100 ${i === arr.length - 1 ? 'border-primary' : ''}`}>
                  <div className="label mb-1">{label}</div>
                  <div className="nilai angka">{rupiah(nilai)}</div>
                </div>
              </div>
            ))}
          </div>

          <div className="small text-secondary mb-3">
            {angka(aktif.jumlahNota)} nota selama shift ini · QRIS/Transfer{' '}
            {rupiah(aktif.penjualanNontunai)} · Tempo {rupiah(aktif.penjualanTempo)}. Keduanya
            tidak masuk laci, jadi tidak ikut dihitung sebagai kas.
          </div>

          <div className="d-flex flex-wrap gap-2 mb-3">
            <button className="btn btn-oranye" onClick={() => setBukaTutup(true)}>
              Tutup shift &amp; serah terima
            </button>
            <button className="btn btn-outline-secondary" onClick={() => setBukaKas(true)}>
              <i className="bi bi-wallet2 me-1" />
              Catat kas keluar / masuk
            </button>
          </div>

          {/* Uang yang keluar-masuk laci di luar penjualan. Tanpa dicatat di sini,
              pengeluaran semacam ini muncul sebagai selisih kurang saat tutup shift. */}
          <div className="border-top pt-3">
            <h3 className="h6 mb-2">Kas di luar penjualan</h3>
            {mutasi.length === 0 ? (
              <p className="small text-secondary mb-0">
                Belum ada. Catat di sini setiap uang yang keluar dari laci untuk keperluan
                lain — beli galon, bayar parkir, kasbon — supaya tidak terbaca sebagai
                selisih saat serah terima.
              </p>
            ) : (
              <div className="table-responsive">
                <table className="table tabel-rapi mb-0 align-middle">
                  <thead>
                    <tr>
                      <th>Nomor</th>
                      <th>Waktu</th>
                      <th>Kategori</th>
                      <th>Keterangan</th>
                      <th className="text-end">Jumlah</th>
                    </tr>
                  </thead>
                  <tbody>
                    {mutasi.map((m) => (
                      <tr key={m.id}>
                        <td className="small">{m.nomor}</td>
                        <td className="small">{waktu(m.waktu)}</td>
                        <td>
                          <span className="badge text-bg-secondary">{m.kategori}</span>
                        </td>
                        <td className="small">{m.keterangan}</td>
                        <td
                          className={`text-end angka fw-semibold ${
                            m.jenis === 'Keluar' ? 'text-danger' : 'text-success'
                          }`}
                        >
                          {m.jenis === 'Keluar' ? '-' : '+'}
                          {rupiah(m.jumlah)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      <h2 className="h6 mb-2">Riwayat shift</h2>
      <p className="small text-secondary">
        {penyelia
          ? 'Seluruh kasir di cabang ini.'
          : 'Shift milikmu sendiri. Pemilik dan Admin dapat melihat seluruh kasir.'}
      </p>

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Nomor</th>
                <th>Kasir</th>
                <th>Dibuka</th>
                <th>Ditutup</th>
                <th className="text-end">Nota</th>
                <th className="text-end">Kas seharusnya</th>
                <th className="text-end">Kas dihitung</th>
                <th className="text-end">Selisih</th>
              </tr>
            </thead>
            <tbody>
              {riwayat.length === 0 && (
                <tr>
                  <td colSpan={8} className="text-center text-secondary py-4">
                    Belum ada shift yang tercatat.
                  </td>
                </tr>
              )}
              {riwayat.map((s) => (
                <tr key={s.id}>
                  <td>
                    <button className="btn btn-sm btn-link p-0 fw-semibold" onClick={() => setDetail(s)}>
                      {s.nomor}
                    </button>
                  </td>
                  <td>{s.kasir}</td>
                  <td className="small">{waktu(s.dibukaPada)}</td>
                  <td className="small">
                    {s.ditutupPada ? (
                      waktu(s.ditutupPada)
                    ) : (
                      <span className="badge text-bg-success">Masih terbuka</span>
                    )}
                  </td>
                  <td className="text-end angka">{angka(s.jumlahNota)}</td>
                  <td className="text-end angka">{rupiah(s.kasSistem)}</td>
                  <td className="text-end angka">{s.kasFisik == null ? '—' : rupiah(s.kasFisik)}</td>
                  <td className="text-end angka">
                    {s.selisih == null ? (
                      '—'
                    ) : (
                      <span
                        className={
                          s.selisih === 0 ? 'text-success' : s.selisih < 0 ? 'text-danger' : 'text-warning'
                        }
                      >
                        {rupiah(s.selisih)}
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* ---------- Tutup shift ---------- */}
      {bukaTutup && aktif && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Tutup shift {aktif.nomor}</h2>
                <button className="btn-close" onClick={() => setBukaTutup(false)} />
              </div>
              <div className="modal-body">
                <table className="table tabel-rapi align-middle mb-3">
                  <tbody>
                    <tr>
                      <td className="text-secondary">Modal awal</td>
                      <td className="text-end angka">{rupiah(aktif.modalAwal)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Penjualan tunai</td>
                      <td className="text-end angka">{rupiah(aktif.penjualanTunai)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Pelunasan piutang tunai</td>
                      <td className="text-end angka">{rupiah(aktif.setoranPiutang)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Kas masuk lain</td>
                      <td className="text-end angka">{rupiah(aktif.kasMasuk)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Dikembalikan karena retur</td>
                      <td className="text-end angka">-{rupiah(aktif.returTunai)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Kas keluar lain</td>
                      <td className="text-end angka">-{rupiah(aktif.kasKeluar)}</td>
                    </tr>
                    <tr className="fw-semibold">
                      <td>Kas seharusnya</td>
                      <td className="text-end angka">{rupiah(aktif.kasSistem)}</td>
                    </tr>
                  </tbody>
                </table>

                <label className="form-label small fw-semibold">Hasil hitungan uang di laci</label>
                <input
                  type="number"
                  className="form-control form-control-lg angka mb-2"
                  value={kasFisik}
                  onChange={(e) => setKasFisik(e.target.value)}
                  placeholder="0"
                />

                {selisihPratinjau !== null && (
                  <div
                    className={`alert py-2 small mb-2 ${
                      selisihPratinjau === 0
                        ? 'alert-success'
                        : selisihPratinjau < 0
                        ? 'alert-danger'
                        : 'alert-warning'
                    }`}
                  >
                    {selisihPratinjau === 0
                      ? 'Kas cocok dengan catatan.'
                      : selisihPratinjau < 0
                      ? `Kurang ${rupiah(-selisihPratinjau)} dari yang seharusnya.`
                      : `Lebih ${rupiah(selisihPratinjau)} dari yang seharusnya.`}
                  </div>
                )}

                <label className="form-label small fw-semibold">Catatan serah terima</label>
                <textarea
                  className="form-control"
                  rows={2}
                  value={catatanTutup}
                  onChange={(e) => setCatatanTutup(e.target.value)}
                  placeholder="Misal: selisih karena uang kembalian belum ditukar."
                />
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBukaTutup(false)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={tutupShift} disabled={kasFisik === ''}>
                  Tutup shift
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Catat kas di luar penjualan ---------- */}
      {bukaKas && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Catat kas di luar penjualan</h2>
                <button className="btn-close" onClick={() => setBukaKas(false)} />
              </div>
              <div className="modal-body">
                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Arah uang</label>
                    <select
                      className="form-select"
                      value={kasJenis}
                      onChange={(e) => setKasJenis(e.target.value)}
                    >
                      <option value="Keluar">Keluar dari laci</option>
                      <option value="Masuk">Masuk ke laci</option>
                    </select>
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Kategori</label>
                    <select
                      className="form-select"
                      value={kasKategori}
                      onChange={(e) => setKasKategori(e.target.value)}
                    >
                      {KATEGORI.map((k) => (
                        <option key={k} value={k}>
                          {k}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <label className="form-label small fw-semibold">Jumlah</label>
                <input
                  type="number"
                  className="form-control form-control-lg angka mb-3"
                  value={kasJumlah}
                  onChange={(e) => setKasJumlah(e.target.value)}
                  placeholder="0"
                />

                <label className="form-label small fw-semibold">Keterangan</label>
                <input
                  className="form-control"
                  value={kasKeterangan}
                  onChange={(e) => setKasKeterangan(e.target.value)}
                  placeholder="Misal: beli galon air untuk toko."
                />
                <p className="small text-secondary mt-2 mb-0">
                  Keterangan wajib diisi — ini satu-satunya penjelas ke mana uang itu pergi
                  saat catatan ini dibaca kembali nanti.
                </p>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBukaKas(false)}>
                  Batal
                </button>
                <button
                  className="btn btn-oranye"
                  onClick={catatKas}
                  disabled={kasJumlah === '' || Number(kasJumlah) <= 0 || kasKeterangan.trim() === ''}
                >
                  Simpan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Detail shift ---------- */}
      {detail && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Shift {detail.nomor}</h2>
                <button className="btn-close" onClick={() => setDetail(null)} />
              </div>
              <div className="modal-body">
                <div className="small text-secondary mb-3">
                  {detail.kasir} · dibuka {waktu(detail.dibukaPada)}
                  {detail.ditutupPada ? ` · ditutup ${waktu(detail.ditutupPada)}` : ' · masih terbuka'}
                </div>

                <table className="table tabel-rapi align-middle mb-3">
                  <tbody>
                    <tr>
                      <td className="text-secondary">Modal awal</td>
                      <td className="text-end angka">{rupiah(detail.modalAwal)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Jumlah nota</td>
                      <td className="text-end angka">{angka(detail.jumlahNota)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Penjualan tunai</td>
                      <td className="text-end angka">{rupiah(detail.penjualanTunai)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">QRIS / Transfer</td>
                      <td className="text-end angka">{rupiah(detail.penjualanNontunai)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Penjualan tempo</td>
                      <td className="text-end angka">{rupiah(detail.penjualanTempo)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Pelunasan piutang tunai</td>
                      <td className="text-end angka">{rupiah(detail.setoranPiutang)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Kas masuk lain</td>
                      <td className="text-end angka">{rupiah(detail.kasMasuk)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Dikembalikan karena retur</td>
                      <td className="text-end angka">-{rupiah(detail.returTunai)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Kas keluar lain</td>
                      <td className="text-end angka">-{rupiah(detail.kasKeluar)}</td>
                    </tr>
                    <tr className="fw-semibold">
                      <td>Kas seharusnya</td>
                      <td className="text-end angka">{rupiah(detail.kasSistem)}</td>
                    </tr>
                    {detail.kasFisik != null && (
                      <>
                        <tr>
                          <td className="text-secondary">Kas dihitung</td>
                          <td className="text-end angka">{rupiah(detail.kasFisik)}</td>
                        </tr>
                        <tr className="fw-semibold">
                          <td>Selisih</td>
                          <td className="text-end angka">{rupiah(detail.selisih)}</td>
                        </tr>
                      </>
                    )}
                  </tbody>
                </table>

                {detail.catatanBuka && (
                  <p className="small mb-1">
                    <span className="text-secondary">Catatan buka:</span> {detail.catatanBuka}
                  </p>
                )}
                {detail.catatanTutup && (
                  <p className="small mb-0">
                    <span className="text-secondary">Catatan tutup:</span> {detail.catatanTutup}
                  </p>
                )}
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setDetail(null)}>
                  Tutup
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
