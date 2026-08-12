import { useEffect, useState } from 'react'
import { api, rupiah, angka, waktu, ambilPengguna } from '../lib/api'

export default function Nota() {
  const pengguna = ambilPengguna()
  // Pembatalan menghapus penjualan dari seluruh laporan, jadi hanya penyelia.
  const bolehBatal = pengguna?.peran === 'Pemilik' || pengguna?.peran === 'Admin'

  const [daftar, setDaftar] = useState([])
  const [dari, setDari] = useState('')
  const [sampai, setSampai] = useState('')
  const [detail, setDetail] = useState(null)
  const [batal, setBatal] = useState(null)
  const [alasanBatal, setAlasanBatal] = useState('')
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat(filtrDari = dari, filtrSampai = sampai) {
    setGalat(null)
    try {
      const q = new URLSearchParams()
      if (filtrDari) q.set('dari', filtrDari)
      if (filtrSampai) q.set('sampai', filtrSampai)
      // Nota batal tetap ditampilkan di sini — jejaknya justru yang perlu terlihat.
      q.set('termasukBatal', 'true')
      q.set('batas', '200')
      setDaftar(await api(`/api/penjualan?${q.toString()}`))
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function batalkanNota() {
    setGalat(null)
    try {
      const hasil = await api(`/api/penjualan/${batal.id}/batal`, {
        method: 'POST',
        body: { alasan: alasanBatal }
      })
      setPesan(`Nota ${hasil.nomor} dibatalkan. Barangnya sudah dikembalikan ke stok.`)
      setBatal(null)
      setAlasanBatal('')
      setDetail(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  function reset() {
    setDari('')
    setSampai('')
    muat('', '')
  }

  function cetakUlang(id) {
    window.open(
      `${window.location.origin}${window.location.pathname}#/struk/${id}`,
      '_blank',
      'width=380,height=650'
    )
  }

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Nota</h1>
      </div>

      <div className="kartu p-3 mb-3">
        <div className="row g-2 align-items-end">
          <div className="col-auto">
            <label className="form-label small fw-semibold">Dari tanggal</label>
            <input type="date" className="form-control" value={dari} onChange={(e) => setDari(e.target.value)} />
          </div>
          <div className="col-auto">
            <label className="form-label small fw-semibold">Sampai tanggal</label>
            <input
              type="date"
              className="form-control"
              value={sampai}
              onChange={(e) => setSampai(e.target.value)}
            />
          </div>
          <div className="col-auto">
            <button className="btn btn-oranye" onClick={() => muat()}>
              Terapkan
            </button>
          </div>
          <div className="col-auto">
            <button className="btn btn-outline-secondary" onClick={reset}>
              Reset
            </button>
          </div>
        </div>
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Nomor</th>
                <th>Waktu</th>
                <th>Pelanggan</th>
                <th>Kasir</th>
                <th>Metode</th>
                <th className="text-end">Total</th>
                <th className="text-end">Laba kotor</th>
                <th style={{ width: 110 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={8} className="text-center text-secondary py-4">
                    Belum ada nota pada rentang ini.
                  </td>
                </tr>
              )}
              {daftar.map((n) => {
                const dibatalkan = n.status === 'Batal'
                return (
                  <tr key={n.id} className={dibatalkan ? 'text-secondary' : ''}>
                    <td>
                      <button
                        className={`btn btn-sm btn-link p-0 fw-semibold ${
                          dibatalkan ? 'text-secondary text-decoration-line-through' : ''
                        }`}
                        onClick={() => setDetail(n)}
                      >
                        {n.nomor}
                      </button>
                      {dibatalkan && <span className="badge text-bg-danger ms-2">Batal</span>}
                    </td>
                    <td className="small">{waktu(n.waktu)}</td>
                    <td>{n.pelanggan || 'Umum'}</td>
                    <td>{n.kasir}</td>
                    <td>
                      <span className="badge text-bg-secondary">{n.metodeBayar}</span>
                    </td>
                    <td className="text-end angka">{rupiah(n.total)}</td>
                    <td className="text-end angka">{dibatalkan ? '—' : rupiah(n.labaKotor)}</td>
                    <td className="text-end">
                      {bolehBatal && !dibatalkan && (
                        <button
                          className="btn btn-sm btn-outline-danger"
                          onClick={() => {
                            setBatal(n)
                            setAlasanBatal('')
                          }}
                        >
                          Batalkan
                        </button>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </div>

      {detail && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Nota {detail.nomor}</h2>
                <button className="btn-close" onClick={() => setDetail(null)} />
              </div>
              <div className="modal-body">
                <div className="small text-secondary mb-2">
                  {waktu(detail.waktu)} · Kasir {detail.kasir} · {detail.pelanggan || 'Pembeli umum'}
                </div>

                {detail.status === 'Batal' && (
                  <div className="alert alert-danger py-2 small">
                    <strong>Nota ini dibatalkan.</strong>
                    {detail.alasanBatal ? ` Alasan: ${detail.alasanBatal}` : ''} Barangnya sudah
                    dikembalikan ke stok dan nota ini tidak dihitung di laporan mana pun.
                  </div>
                )}

                <table className="table tabel-rapi align-middle mb-3">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th style={{ width: 90 }}>Qty</th>
                      <th style={{ width: 120 }} className="text-end">
                        Harga
                      </th>
                      <th style={{ width: 120 }} className="text-end">
                        Subtotal
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.baris.map((b, i) => (
                      <tr key={i}>
                        <td>{b.produk}</td>
                        <td className="angka">
                          {angka(b.qty, 2)} {b.satuanNama}
                        </td>
                        <td className="text-end angka">{rupiah(b.hargaSatuan)}</td>
                        <td className="text-end angka">{rupiah(b.subtotal)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                <div className="d-flex justify-content-between small">
                  <span className="text-secondary">Subtotal</span>
                  <span className="angka">{rupiah(detail.subtotal)}</span>
                </div>
                {detail.diskon > 0 && (
                  <div className="d-flex justify-content-between small">
                    <span className="text-secondary">Diskon</span>
                    <span className="angka">-{rupiah(detail.diskon)}</span>
                  </div>
                )}
                <div className="d-flex justify-content-between fw-semibold mt-1">
                  <span>Total</span>
                  <span className="angka">{rupiah(detail.total)}</span>
                </div>
                <div className="d-flex justify-content-between small">
                  <span className="text-secondary">Dibayar ({detail.metodeBayar})</span>
                  <span className="angka">{rupiah(detail.dibayar)}</span>
                </div>
                <div className="d-flex justify-content-between small">
                  <span className="text-secondary">Kembalian</span>
                  <span className="angka">{rupiah(detail.kembalian)}</span>
                </div>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setDetail(null)}>
                  Tutup
                </button>
                <button className="btn btn-oranye" onClick={() => cetakUlang(detail.id)}>
                  Cetak ulang
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Pembatalan nota ---------- */}
      {batal && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Batalkan nota {batal.nomor}</h2>
                <button className="btn-close" onClick={() => setBatal(null)} />
              </div>
              <div className="modal-body">
                <p className="small text-secondary">
                  Pembatalan dipakai untuk nota yang <em>salah dicatat</em> — bukan untuk barang
                  yang dikembalikan pembeli. Kalau barangnya memang kembali ke rak, catat
                  sebagai retur supaya nilainya terlihat di laporan.
                </p>

                <table className="table tabel-rapi align-middle mb-3">
                  <tbody>
                    <tr>
                      <td className="text-secondary">Total nota</td>
                      <td className="text-end angka">{rupiah(batal.total)}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Cara bayar</td>
                      <td className="text-end">{batal.metodeBayar}</td>
                    </tr>
                    <tr>
                      <td className="text-secondary">Jumlah barang</td>
                      <td className="text-end angka">{angka(batal.baris.length)} jenis</td>
                    </tr>
                  </tbody>
                </table>

                <label className="form-label small fw-semibold">Alasan pembatalan</label>
                <textarea
                  className="form-control"
                  rows={2}
                  value={alasanBatal}
                  onChange={(e) => setAlasanBatal(e.target.value)}
                  placeholder="Misal: barang terpindai dua kali."
                />
                <p className="small text-secondary mt-2 mb-0">
                  Alasan dan nama pembatalnya disimpan bersama nota.
                </p>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBatal(null)}>
                  Jangan batalkan
                </button>
                <button
                  className="btn btn-danger"
                  onClick={batalkanNota}
                  disabled={alasanBatal.trim() === ''}
                >
                  Batalkan nota
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
