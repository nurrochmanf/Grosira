import { useEffect, useState } from 'react'
import { api, rupiah, tanggal, angka } from '../lib/api'

export default function Pembelian() {
  const [daftar, setDaftar] = useState([])
  const [pemasok, setPemasok] = useState([])
  const [produk, setProduk] = useState([])
  const [buka, setBuka] = useState(false)
  const [pemasokId, setPemasokId] = useState('')
  const [baris, setBaris] = useState([])
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [d, s, p] = await Promise.all([
        api('/api/pembelian'),
        api('/api/pemasok'),
        api('/api/produk?batas=200')
      ])
      setDaftar(d)
      setPemasok(s)
      setProduk(p)
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
  }, [])

  function tambahBaris() {
    const p = produk[0]
    if (!p) return
    setBaris([
      ...baris,
      {
        produkId: p.id,
        satuanNama: p.satuan?.[0]?.nama || p.satuanDasar,
        qty: 1,
        hargaSatuan: p.hargaPokokRata || 0
      }
    ])
  }

  function ubah(i, tambalan) {
    const salin = [...baris]
    salin[i] = { ...salin[i], ...tambalan }
    setBaris(salin)
  }

  const total = baris.reduce((t, b) => t + Number(b.qty) * Number(b.hargaSatuan), 0)

  async function simpan() {
    try {
      const hasil = await api('/api/pembelian', {
        method: 'POST',
        body: {
          pemasokId,
          tanggal: null,
          catatan: null,
          baris: baris.map((b) => ({
            produkId: b.produkId,
            satuanNama: b.satuanNama,
            qty: Number(b.qty),
            hargaSatuan: Number(b.hargaSatuan),
            batchKode: null,
            kedaluwarsa: null
          }))
        }
      })
      setPesan(`Pesanan ${hasil.nomor} tersimpan. Tekan "Terima barang" setelah barang datang.`)
      setBuka(false)
      setBaris([])
      setPemasokId('')
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function terima(p) {
    try {
      const hasil = await api(`/api/pembelian/${p.id}/terima`, { method: 'POST' })
      setPesan(hasil.pesan)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Pembelian</h1>
        <button className="btn btn-oranye" onClick={() => setBuka(true)}>
          Pesanan baru
        </button>
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Nomor</th>
                <th>Pemasok</th>
                <th>Tanggal</th>
                <th>Jatuh tempo</th>
                <th className="text-end">Total</th>
                <th>Status</th>
                <th style={{ width: 150 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={7} className="text-center text-secondary py-4">
                    Belum ada pesanan pembelian.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id}>
                  <td className="fw-semibold">{p.nomor}</td>
                  <td>{p.pemasok}</td>
                  <td className="small">{tanggal(p.tanggal)}</td>
                  <td className="small">{p.jatuhTempo ? tanggal(p.jatuhTempo) : '—'}</td>
                  <td className="text-end angka">{rupiah(p.total)}</td>
                  <td>
                    <span
                      className={`badge ${
                        p.status === 'Diterima' ? 'text-bg-success' : 'text-bg-secondary'
                      }`}
                    >
                      {p.status}
                    </span>
                  </td>
                  <td className="text-end">
                    {p.status !== 'Diterima' && (
                      <button className="btn btn-sm btn-outline-primary" onClick={() => terima(p)}>
                        Terima barang
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {buka && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Pesanan pembelian baru</h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>

              <div className="modal-body">
                <label className="form-label small fw-semibold">Pemasok</label>
                <select
                  className="form-select mb-3"
                  value={pemasokId}
                  onChange={(e) => setPemasokId(e.target.value)}
                >
                  <option value="">Pilih pemasok</option>
                  {pemasok.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.nama} · tempo {s.tempoHari} hari
                    </option>
                  ))}
                </select>

                <table className="table tabel-rapi align-middle">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th style={{ width: 110 }}>Satuan</th>
                      <th style={{ width: 90 }}>Qty</th>
                      <th style={{ width: 140 }}>Harga beli</th>
                      <th style={{ width: 40 }} />
                    </tr>
                  </thead>
                  <tbody>
                    {baris.map((b, i) => {
                      const p = produk.find((x) => x.id === b.produkId)
                      return (
                        <tr key={i}>
                          <td>
                            <select
                              className="form-select form-select-sm"
                              value={b.produkId}
                              onChange={(e) => ubah(i, { produkId: e.target.value })}
                            >
                              {produk.map((x) => (
                                <option key={x.id} value={x.id}>
                                  {x.nama}
                                </option>
                              ))}
                            </select>
                          </td>
                          <td>
                            <select
                              className="form-select form-select-sm"
                              value={b.satuanNama}
                              onChange={(e) => ubah(i, { satuanNama: e.target.value })}
                            >
                              {(p?.satuan || []).map((s) => (
                                <option key={s.nama} value={s.nama}>
                                  {s.nama}
                                </option>
                              ))}
                            </select>
                          </td>
                          <td>
                            <input
                              type="number"
                              className="form-control form-control-sm angka"
                              value={b.qty}
                              onChange={(e) => ubah(i, { qty: e.target.value })}
                            />
                          </td>
                          <td>
                            <input
                              type="number"
                              className="form-control form-control-sm angka"
                              value={b.hargaSatuan}
                              onChange={(e) => ubah(i, { hargaSatuan: e.target.value })}
                            />
                          </td>
                          <td>
                            <button
                              className="btn btn-sm btn-link text-danger p-0"
                              onClick={() => setBaris(baris.filter((_, j) => j !== i))}
                            >
                              <i className="bi bi-x-lg" />
                            </button>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>

                <button className="btn btn-sm btn-outline-secondary" onClick={tambahBaris}>
                  Tambah barang
                </button>

                <div className="d-flex justify-content-between mt-3 pt-3 border-top">
                  <span className="fw-semibold">Total pesanan</span>
                  <span className="angka fw-bold fs-5">{rupiah(total)}</span>
                </div>
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBuka(false)}>
                  Batal
                </button>
                <button
                  className="btn btn-oranye"
                  onClick={simpan}
                  disabled={!pemasokId || baris.length === 0}
                >
                  Simpan pesanan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
