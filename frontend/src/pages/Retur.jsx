import { useEffect, useState } from 'react'
import { api, rupiah, angka, tanggal, waktu } from '../lib/api'

const TAB = [
  ['penjualan', 'Retur penjualan'],
  ['pembelian', 'Retur pembelian']
]

/**
 * Retur dua arah. Nota dan pesanan aslinya tidak pernah diubah — yang dicatat
 * di sini adalah dokumen koreksi tersendiri, sehingga jejak kejadiannya utuh.
 */
export default function Retur() {
  const [tab, setTab] = useState('penjualan')

  const [daftar, setDaftar] = useState([])
  const [sumberPilihan, setSumberPilihan] = useState([])   // nota / pesanan yang bisa diretur
  const [buka, setBuka] = useState(false)
  const [dokumenId, setDokumenId] = useState('')
  const [sumber, setSumber] = useState(null)               // isi dokumen + sisa yang boleh diretur
  const [qty, setQty] = useState({})                       // barisId -> kuantitas yang diretur
  const [alasan, setAlasan] = useState('')
  const [detail, setDetail] = useState(null)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  const jual = tab === 'penjualan'

  async function muat() {
    setGalat(null)
    try {
      const [d, s] = await Promise.all([
        api(`/api/retur/${tab}?batas=200`),
        api(jual ? '/api/penjualan?batas=100' : '/api/pembelian')
      ])
      setDaftar(d)
      // Pesanan pembelian hanya bisa diretur setelah barangnya benar-benar diterima.
      setSumberPilihan(jual ? s : s.filter((p) => p.status === 'Diterima'))
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    setDaftar([])
    setSumberPilihan([])
    muat()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [tab])

  async function pilihDokumen(id) {
    setDokumenId(id)
    setSumber(null)
    setQty({})
    if (!id) return
    try {
      setSumber(await api(`/api/retur/${tab}/sumber/${id}`))
    } catch (e) {
      setGalat(e.message)
    }
  }

  function tutupForm() {
    setBuka(false)
    setDokumenId('')
    setSumber(null)
    setQty({})
    setAlasan('')
  }

  const barisTerpilih = Object.entries(qty)
    .map(([barisId, nilai]) => ({ barisId, qty: Number(nilai) }))
    .filter((b) => b.qty > 0)

  const totalRetur = (sumber?.baris || []).reduce((t, b) => {
    const q = Number(qty[b.barisId] || 0)
    return t + (q > 0 ? q * b.hargaSatuan : 0)
  }, 0)

  async function simpan() {
    setGalat(null)
    try {
      const hasil = await api(`/api/retur/${tab}`, {
        method: 'POST',
        body: jual
          ? { penjualanId: dokumenId, alasan: alasan || null, baris: barisTerpilih }
          : { pembelianId: dokumenId, alasan: alasan || null, baris: barisTerpilih }
      })
      setPesan(
        jual
          ? `Retur ${hasil.nomor} tersimpan. Stok kembali, ${
              hasil.mengurangiPiutang > 0 ? `piutang berkurang ${rupiah(hasil.mengurangiPiutang)}` : 'uang'
            }${
              hasil.dikembalikanTunai > 0
                ? ` ${rupiah(hasil.dikembalikanTunai)} dikembalikan ke pelanggan.`
                : '.'
            }`
          : `Retur ${hasil.nomor} tersimpan. Stok keluar dan hutang berkurang ${rupiah(
              hasil.mengurangiHutang
            )}.`
      )
      tutupForm()
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 merek mb-0 me-auto">Retur</h1>
        <button className="btn btn-oranye" onClick={() => setBuka(true)}>
          {jual ? 'Retur dari pelanggan' : 'Retur ke pemasok'}
        </button>
      </div>

      <ul className="nav nav-pills mb-3 gap-1">
        {TAB.map(([nilai, label]) => (
          <li className="nav-item" key={nilai}>
            <button className={`nav-link ${tab === nilai ? 'active' : ''}`} onClick={() => setTab(nilai)}>
              {label}
            </button>
          </li>
        ))}
      </ul>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              {jual ? (
                <tr>
                  <th>Nomor</th>
                  <th>Waktu</th>
                  <th>Nota asal</th>
                  <th>Pelanggan</th>
                  <th className="text-end">Nilai retur</th>
                  <th className="text-end">Potong piutang</th>
                  <th className="text-end">Uang kembali</th>
                </tr>
              ) : (
                <tr>
                  <th>Nomor</th>
                  <th>Tanggal</th>
                  <th>Pesanan asal</th>
                  <th>Pemasok</th>
                  <th className="text-end">Nilai retur</th>
                  <th className="text-end">Potong hutang</th>
                </tr>
              )}
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={jual ? 7 : 6} className="text-center text-secondary py-4">
                    Belum ada retur yang tercatat.
                  </td>
                </tr>
              )}
              {daftar.map((r) => (
                <tr key={r.id}>
                  <td>
                    <button className="btn btn-sm btn-link p-0 fw-semibold" onClick={() => setDetail(r)}>
                      {r.nomor}
                    </button>
                  </td>
                  <td className="small">{jual ? waktu(r.waktu) : tanggal(r.tanggal)}</td>
                  <td className="small">{jual ? r.nomorNota : r.nomorPembelian}</td>
                  <td>{jual ? r.pelanggan || 'Umum' : r.pemasok}</td>
                  <td className="text-end angka fw-semibold">{rupiah(r.total)}</td>
                  {jual ? (
                    <>
                      <td className="text-end angka">{rupiah(r.mengurangiPiutang)}</td>
                      <td className="text-end angka">{rupiah(r.dikembalikanTunai)}</td>
                    </>
                  ) : (
                    <td className="text-end angka">{rupiah(r.mengurangiHutang)}</td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* ---------- Form retur baru ---------- */}
      {buka && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">
                  {jual ? 'Retur barang dari pelanggan' : 'Retur barang ke pemasok'}
                </h2>
                <button className="btn-close" onClick={tutupForm} />
              </div>

              <div className="modal-body">
                <label className="form-label small fw-semibold">
                  {jual ? 'Nota penjualan' : 'Pesanan pembelian yang sudah diterima'}
                </label>
                <select
                  className="form-select mb-3"
                  value={dokumenId}
                  onChange={(e) => pilihDokumen(e.target.value)}
                >
                  <option value="">{jual ? 'Pilih nota' : 'Pilih pesanan'}</option>
                  {sumberPilihan.map((s) =>
                    jual ? (
                      <option key={s.id} value={s.id}>
                        {s.nomor} · {waktu(s.waktu)} · {s.pelanggan || 'Umum'} · {rupiah(s.total)}
                      </option>
                    ) : (
                      <option key={s.id} value={s.id}>
                        {s.nomor} · {tanggal(s.tanggal)} · {s.pemasok} · {rupiah(s.total)}
                      </option>
                    )
                  )}
                </select>

                {sumber && (
                  <>
                    <div className="small text-secondary mb-2">
                      {jual ? (
                        <>
                          Nota {sumber.nomor} · {sumber.metodeBayar} · total {rupiah(sumber.total)}
                          {sumber.sisaPiutang > 0 && (
                            <> · sisa piutang {rupiah(sumber.sisaPiutang)}</>
                          )}
                        </>
                      ) : (
                        <>
                          Pesanan {sumber.nomor} · {sumber.pemasok} · total {rupiah(sumber.total)}
                          {sumber.sisaHutang > 0 && <> · sisa hutang {rupiah(sumber.sisaHutang)}</>}
                        </>
                      )}
                    </div>

                    <table className="table tabel-rapi align-middle">
                      <thead>
                        <tr>
                          <th>Barang</th>
                          <th className="text-end" style={{ width: 110 }}>
                            Dibeli
                          </th>
                          <th className="text-end" style={{ width: 110 }}>
                            Sisa bisa retur
                          </th>
                          <th style={{ width: 120 }}>Qty diretur</th>
                          <th className="text-end" style={{ width: 130 }}>
                            Nilai
                          </th>
                        </tr>
                      </thead>
                      <tbody>
                        {sumber.baris.map((b) => {
                          const q = Number(qty[b.barisId] || 0)
                          return (
                            <tr key={b.barisId} className={b.sisaQty <= 0 ? 'text-secondary' : ''}>
                              <td>{b.produk}</td>
                              <td className="text-end angka">
                                {angka(b.qty, 2)} {b.satuanNama}
                              </td>
                              <td className="text-end angka">
                                {angka(b.sisaQty, 2)} {b.satuanNama}
                              </td>
                              <td>
                                <input
                                  type="number"
                                  className="form-control form-control-sm angka"
                                  min={0}
                                  max={b.sisaQty}
                                  step="any"
                                  disabled={b.sisaQty <= 0}
                                  value={qty[b.barisId] ?? ''}
                                  onChange={(e) =>
                                    setQty({ ...qty, [b.barisId]: e.target.value })
                                  }
                                />
                              </td>
                              <td className="text-end angka">
                                {q > 0 ? rupiah(q * b.hargaSatuan) : '—'}
                              </td>
                            </tr>
                          )
                        })}
                      </tbody>
                    </table>

                    <label className="form-label small fw-semibold">Alasan retur</label>
                    <input
                      className="form-control mb-3"
                      value={alasan}
                      onChange={(e) => setAlasan(e.target.value)}
                      placeholder="Misal: kemasan rusak, barang salah kirim."
                    />

                    <div className="d-flex justify-content-between pt-3 border-top">
                      <span className="fw-semibold">Perkiraan nilai retur</span>
                      <span className="angka fw-bold fs-5">{rupiah(totalRetur)}</span>
                    </div>
                    <p className="small text-secondary mb-0 mt-1">
                      {jual
                        ? 'Angka akhir dihitung ulang di server dengan memperhitungkan diskon nota.'
                        : 'Stok akan berkurang saat retur disimpan; bila barangnya sudah terjual, retur ditolak.'}
                    </p>
                  </>
                )}
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={tutupForm}>
                  Batal
                </button>
                <button
                  className="btn btn-oranye"
                  onClick={simpan}
                  disabled={!dokumenId || barisTerpilih.length === 0}
                >
                  Simpan retur
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Detail retur ---------- */}
      {detail && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Retur {detail.nomor}</h2>
                <button className="btn-close" onClick={() => setDetail(null)} />
              </div>
              <div className="modal-body">
                <div className="small text-secondary mb-2">
                  {jual
                    ? `${waktu(detail.waktu)} · atas nota ${detail.nomorNota} · ${
                        detail.pelanggan || 'Pembeli umum'
                      }`
                    : `${tanggal(detail.tanggal)} · atas pesanan ${detail.nomorPembelian} · ${detail.pemasok}`}
                </div>
                {detail.alasan && <p className="small mb-3">Alasan: {detail.alasan}</p>}

                <table className="table tabel-rapi align-middle mb-3">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th style={{ width: 90 }}>Qty</th>
                      <th className="text-end" style={{ width: 120 }}>
                        Harga
                      </th>
                      <th className="text-end" style={{ width: 120 }}>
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

                <div className="d-flex justify-content-between fw-semibold">
                  <span>Nilai retur</span>
                  <span className="angka">{rupiah(detail.total)}</span>
                </div>
                {jual ? (
                  <>
                    <div className="d-flex justify-content-between small">
                      <span className="text-secondary">Mengurangi piutang</span>
                      <span className="angka">{rupiah(detail.mengurangiPiutang)}</span>
                    </div>
                    <div className="d-flex justify-content-between small">
                      <span className="text-secondary">Uang dikembalikan</span>
                      <span className="angka">{rupiah(detail.dikembalikanTunai)}</span>
                    </div>
                    <div className="d-flex justify-content-between small">
                      <span className="text-secondary">Laba yang dibatalkan</span>
                      <span className="angka">{rupiah(detail.labaKoreksi)}</span>
                    </div>
                  </>
                ) : (
                  <div className="d-flex justify-content-between small">
                    <span className="text-secondary">Mengurangi hutang</span>
                    <span className="angka">{rupiah(detail.mengurangiHutang)}</span>
                  </div>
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
