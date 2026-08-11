import { useEffect, useState } from 'react'
import { api, rupiah, angka, waktu } from '../lib/api'

export default function Nota() {
  const [daftar, setDaftar] = useState([])
  const [dari, setDari] = useState('')
  const [sampai, setSampai] = useState('')
  const [detail, setDetail] = useState(null)
  const [galat, setGalat] = useState(null)

  async function muat(filtrDari = dari, filtrSampai = sampai) {
    setGalat(null)
    try {
      const q = new URLSearchParams()
      if (filtrDari) q.set('dari', filtrDari)
      if (filtrSampai) q.set('sampai', filtrSampai)
      q.set('batas', '200')
      setDaftar(await api(`/api/penjualan?${q.toString()}`))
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
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={7} className="text-center text-secondary py-4">
                    Belum ada nota pada rentang ini.
                  </td>
                </tr>
              )}
              {daftar.map((n) => (
                <tr key={n.id}>
                  <td>
                    <button className="btn btn-sm btn-link p-0 fw-semibold" onClick={() => setDetail(n)}>
                      {n.nomor}
                    </button>
                  </td>
                  <td className="small">{waktu(n.waktu)}</td>
                  <td>{n.pelanggan || 'Umum'}</td>
                  <td>{n.kasir}</td>
                  <td>
                    <span className="badge text-bg-secondary">{n.metodeBayar}</span>
                  </td>
                  <td className="text-end angka">{rupiah(n.total)}</td>
                  <td className="text-end angka">{rupiah(n.labaKotor)}</td>
                </tr>
              ))}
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
    </>
  )
}
