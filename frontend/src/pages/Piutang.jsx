import { useEffect, useState } from 'react'
import { api, rupiah, tanggal } from '../lib/api'

export default function Piutang() {
  const [daftar, setDaftar] = useState([])
  const [ringkasan, setRingkasan] = useState([])
  const [hanyaLewat, setHanyaLewat] = useState(false)
  const [bayar, setBayar] = useState(null)
  const [jumlahBayar, setJumlahBayar] = useState('')
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [d, r] = await Promise.all([
        api(`/api/piutang?hanyaLewatTempo=${hanyaLewat}`),
        api('/api/piutang/ringkasan')
      ])
      setDaftar(d)
      setRingkasan(r)
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [hanyaLewat])

  async function simpanPembayaran() {
    try {
      await api(`/api/piutang/${bayar.id}/bayar`, {
        method: 'POST',
        body: { jumlah: Number(jumlahBayar), metode: 'Tunai', catatan: null }
      })
      setPesan(`Pembayaran ${rupiah(jumlahBayar)} dari ${bayar.pelanggan} tercatat.`)
      setBayar(null)
      setJumlahBayar('')
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function kirimPengingat(p) {
    try {
      const hasil = await api(`/api/piutang/${p.id}/pesan-pengingat`)
      window.open(hasil.tautan, '_blank', 'noopener')
    } catch (e) {
      setGalat(e.message)
    }
  }

  return (
    <>
      <h1 className="h4 merek mb-3">Piutang pelanggan</h1>

      <div className="row g-3 mb-4">
        {ringkasan.map((r) => (
          <div className="col-6 col-lg" key={r.ember}>
            <div className="kartu kartu-angka p-3 h-100">
              <div className="label mb-1">{r.ember}</div>
              <div className="nilai angka">{rupiah(r.nilai)}</div>
              <div className="small text-secondary">{r.jumlah} nota</div>
            </div>
          </div>
        ))}
        {ringkasan.length === 0 && (
          <div className="col-12">
            <div className="kartu p-4 text-secondary">Belum ada piutang terbuka.</div>
          </div>
        )}
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="form-check mb-2">
        <input
          className="form-check-input"
          type="checkbox"
          id="lewat"
          checked={hanyaLewat}
          onChange={(e) => setHanyaLewat(e.target.checked)}
        />
        <label className="form-check-label small" htmlFor="lewat">
          Tampilkan hanya yang lewat jatuh tempo
        </label>
      </div>

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Pelanggan</th>
                <th>Nota</th>
                <th>Jatuh tempo</th>
                <th className="text-end">Sisa</th>
                <th>Umur</th>
                <th style={{ width: 200 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={6} className="text-center text-secondary py-4">
                    Tidak ada piutang pada saringan ini.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id}>
                  <td>
                    <div className="fw-semibold">{p.pelanggan}</div>
                    <div className="small text-secondary">{p.telepon || 'nomor belum diisi'}</div>
                  </td>
                  <td className="small">{p.nomorNota}</td>
                  <td className="small">{tanggal(p.jatuhTempo)}</td>
                  <td className="text-end angka fw-semibold">{rupiah(p.sisa)}</td>
                  <td>
                    <span
                      className={`badge ${
                        p.hariLewat <= 0
                          ? 'text-bg-secondary'
                          : p.hariLewat <= 30
                          ? 'text-bg-warning'
                          : 'text-bg-danger'
                      }`}
                    >
                      {p.ember}
                    </span>
                  </td>
                  <td className="text-end">
                    <button
                      className="btn btn-sm btn-oranye me-1"
                      onClick={() => {
                        setBayar(p)
                        setJumlahBayar(String(p.sisa))
                      }}
                    >
                      Catat bayar
                    </button>
                    <button
                      className="btn btn-sm btn-outline-secondary"
                      onClick={() => kirimPengingat(p)}
                      disabled={!p.telepon}
                    >
                      <i className="bi bi-whatsapp" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {bayar && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Catat pembayaran — {bayar.pelanggan}</h2>
                <button className="btn-close" onClick={() => setBayar(null)} />
              </div>
              <div className="modal-body">
                <p className="small text-secondary">
                  Nota {bayar.nomorNota}, sisa {rupiah(bayar.sisa)}.
                </p>
                <label className="form-label small fw-semibold">Jumlah diterima</label>
                <input
                  type="number"
                  className="form-control form-control-lg angka"
                  value={jumlahBayar}
                  onChange={(e) => setJumlahBayar(e.target.value)}
                />
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBayar(null)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpanPembayaran}>
                  Simpan pembayaran
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
