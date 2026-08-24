import { useEffect, useState } from 'react'
import { api, rupiah, tanggal, angka } from '../lib/api'

const WARNA_STATUS = {
  Dipesan: 'text-bg-secondary',
  Sebagian: 'text-bg-warning',
  Diterima: 'text-bg-success',
  Batal: 'text-bg-danger',
  Draft: 'text-bg-light'
}

export default function Pembelian() {
  const [daftar, setDaftar] = useState([])
  const [pemasok, setPemasok] = useState([])
  const [produk, setProduk] = useState([])

  const [buka, setBuka] = useState(false)
  const [ubahId, setUbahId] = useState(null)
  const [pemasokId, setPemasokId] = useState('')
  const [catatan, setCatatan] = useState('')
  const [baris, setBaris] = useState([])

  const [detail, setDetail] = useState(null)
  const [terima, setTerima] = useState(null)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [d, s, p] = await Promise.all([
        api('/api/pembelian'),
        api('/api/pemasok'),
        api('/api/produk?batas=300')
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

  // ------------------------------------------------------------
  // Pesanan: buat & ubah
  // ------------------------------------------------------------

  function bukaBaru() {
    setUbahId(null)
    setPemasokId('')
    setCatatan('')
    setBaris([])
    setGalat(null)
    setBuka(true)
  }

  async function bukaUbah(p) {
    try {
      const d = await api(`/api/pembelian/${p.id}`)
      if (!d.bisaDiubah) {
        setGalat('Pesanan ini sudah ada barang yang diterima, jadi isinya tidak bisa diubah lagi.')
        return
      }
      setUbahId(d.id)
      setPemasokId(d.pemasokId)
      setCatatan(d.catatan || '')
      setBaris(
        d.baris.map((b) => ({
          produkId: b.produkId,
          satuanNama: b.satuanNama,
          qty: b.qty,
          hargaSatuan: b.hargaSatuan
        }))
      )
      setDetail(null)
      setGalat(null)
      setBuka(true)
    } catch (e) {
      setGalat(e.message)
    }
  }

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
    const isi = {
      pemasokId,
      tanggal: null,
      catatan: catatan || null,
      baris: baris.map((b) => ({
        produkId: b.produkId,
        satuanNama: b.satuanNama,
        qty: Number(b.qty),
        hargaSatuan: Number(b.hargaSatuan),
        batchKode: null,
        kedaluwarsa: null
      }))
    }

    try {
      if (ubahId) {
        const hasil = await api(`/api/pembelian/${ubahId}`, { method: 'PUT', body: isi })
        setPesan(`Pesanan ${hasil.nomor} diperbarui.`)
      } else {
        const hasil = await api('/api/pembelian', { method: 'POST', body: isi })
        setPesan(`Pesanan ${hasil.nomor} tersimpan. Tekan "Terima" setelah barang datang.`)
      }
      setBuka(false)
      setGalat(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function batalkanPesanan(p) {
    const alasan = window.prompt(`Alasan pembatalan pesanan ${p.nomor}?`)
    if (alasan === null) return
    if (!alasan.trim()) {
      setGalat('Alasan pembatalan wajib diisi.')
      return
    }
    try {
      const hasil = await api(`/api/pembelian/${p.id}/batal`, {
        method: 'POST',
        body: { alasan }
      })
      setPesan(hasil.pesan)
      setDetail(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  // ------------------------------------------------------------
  // Detail & penerimaan
  // ------------------------------------------------------------

  async function bukaDetail(p) {
    try {
      setDetail(await api(`/api/pembelian/${p.id}`))
      setGalat(null)
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function bukaTerima(p) {
    try {
      const d = await api(`/api/pembelian/${p.id}`)
      const sisa = d.baris.filter((b) => b.sisaQty > 0)
      if (sisa.length === 0) {
        setGalat('Seluruh isi pesanan ini sudah diterima.')
        return
      }
      setTerima({
        pembelian: d,
        nomorSuratJalan: '',
        catatan: '',
        // Prasangka bawaan: yang datang sesuai pesanan. Kasus tersering,
        // dan yang kurang tinggal diturunkan angkanya.
        qty: Object.fromEntries(sisa.map((b) => [b.barisId, b.sisaQty]))
      })
      setDetail(null)
      setGalat(null)
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpanTerima() {
    const isi = {
      tanggal: null,
      nomorSuratJalan: terima.nomorSuratJalan || null,
      catatan: terima.catatan || null,
      baris: Object.entries(terima.qty)
        .map(([barisId, qty]) => ({ barisId, qty: Number(qty), batchKode: null, kedaluwarsa: null }))
        .filter((b) => b.qty > 0)
    }

    try {
      const hasil = await api(`/api/pembelian/${terima.pembelian.id}/terima`, {
        method: 'POST',
        body: isi
      })
      setPesan(hasil.pesan)
      setTerima(null)
      setGalat(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  const totalTerima = terima
    ? terima.pembelian.baris.reduce(
        (t, b) => t + Number(terima.qty[b.barisId] || 0) * Number(b.hargaSatuan),
        0
      )
    : 0

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Pembelian</h1>
        <button className="btn btn-oranye" onClick={bukaBaru}>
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
                <th style={{ width: 190 }} />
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
                    <span className={`badge ${WARNA_STATUS[p.status] || 'text-bg-secondary'}`}>
                      {p.status}
                    </span>
                  </td>
                  <td className="text-end text-nowrap">
                    <button
                      className="btn btn-sm btn-link p-0 me-3"
                      onClick={() => bukaDetail(p)}
                    >
                      Detail
                    </button>
                    {p.status !== 'Diterima' && p.status !== 'Batal' && (
                      <button
                        className="btn btn-sm btn-outline-primary"
                        onClick={() => bukaTerima(p)}
                      >
                        Terima
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* ---------- Pesanan baru / ubah ---------- */}
      {buka && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">
                  {ubahId ? 'Ubah pesanan pembelian' : 'Pesanan pembelian baru'}
                </h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>

              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <div className="row g-2 mb-3">
                  <div className="col-12 col-md-7">
                    <label className="form-label small fw-semibold">Pemasok</label>
                    <select
                      className="form-select"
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
                  </div>
                  <div className="col-12 col-md-5">
                    <label className="form-label small fw-semibold">Catatan</label>
                    <input
                      className="form-control"
                      value={catatan}
                      onChange={(e) => setCatatan(e.target.value)}
                    />
                  </div>
                </div>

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
                  {ubahId ? 'Simpan perubahan' : 'Simpan pesanan'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Detail pesanan ---------- */}
      {detail && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <div>
                  <h2 className="h6 modal-title mb-0">Pesanan {detail.nomor}</h2>
                  <div className="small text-secondary">
                    {detail.pemasok} · {tanggal(detail.tanggal)} ·{' '}
                    <span className={`badge ${WARNA_STATUS[detail.status] || 'text-bg-secondary'}`}>
                      {detail.status}
                    </span>
                  </div>
                </div>
                <button className="btn-close" onClick={() => setDetail(null)} />
              </div>

              <div className="modal-body">
                {detail.status === 'Batal' && detail.alasanBatal && (
                  <div className="alert alert-danger py-2 small">
                    Dibatalkan: {detail.alasanBatal}
                  </div>
                )}

                <table className="table tabel-rapi table-sm align-middle">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th className="text-end">Dipesan</th>
                      <th className="text-end">Diterima</th>
                      <th className="text-end">Belum datang</th>
                      <th className="text-end">Harga</th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.baris.map((b) => (
                      <tr key={b.barisId}>
                        <td>{b.produk}</td>
                        <td className="text-end angka">
                          {angka(b.qty, 2)} {b.satuanNama}
                        </td>
                        <td className="text-end angka">{angka(b.qtyDiterima, 2)}</td>
                        <td className="text-end angka">
                          {b.sisaQty > 0 ? (
                            <span className="text-warning-emphasis fw-semibold">
                              {angka(b.sisaQty, 2)}
                            </span>
                          ) : (
                            <span className="text-secondary">—</span>
                          )}
                        </td>
                        <td className="text-end angka">{rupiah(b.hargaSatuan)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                <h3 className="h6 mt-4">Riwayat penerimaan</h3>
                {detail.penerimaan.length === 0 ? (
                  <p className="small text-secondary">
                    Belum ada barang yang datang atas pesanan ini.
                  </p>
                ) : (
                  <table className="table tabel-rapi table-sm align-middle">
                    <thead>
                      <tr>
                        <th>Nomor</th>
                        <th>Tanggal</th>
                        <th>Surat jalan pemasok</th>
                        <th className="text-end">Nilai</th>
                      </tr>
                    </thead>
                    <tbody>
                      {detail.penerimaan.map((p) => (
                        <tr key={p.id}>
                          <td className="fw-semibold">{p.nomor}</td>
                          <td className="small">{tanggal(p.tanggal)}</td>
                          <td className="small">{p.nomorSuratJalan || '—'}</td>
                          <td className="text-end angka">{rupiah(p.total)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>

              <div className="modal-footer">
                {detail.bisaDiubah && (
                  <>
                    <button
                      className="btn btn-outline-danger me-auto"
                      onClick={() => batalkanPesanan(detail)}
                    >
                      Batalkan pesanan
                    </button>
                    <button className="btn btn-outline-secondary" onClick={() => bukaUbah(detail)}>
                      Ubah isi
                    </button>
                  </>
                )}
                <button className="btn btn-oranye" onClick={() => setDetail(null)}>
                  Tutup
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Penerimaan barang ---------- */}
      {terima && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <div>
                  <h2 className="h6 modal-title mb-0">Terima barang {terima.pembelian.nomor}</h2>
                  <div className="small text-secondary">{terima.pembelian.pemasok}</div>
                </div>
                <button className="btn-close" onClick={() => setTerima(null)} />
              </div>

              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <p className="small text-secondary">
                  Isi kuantitas yang benar-benar datang. Yang kurang tetap tercatat sebagai sisa
                  pesanan dan bisa diterima lagi saat kiriman berikutnya tiba. Hutang yang tercatat
                  hanya sebesar barang yang masuk hari ini.
                </p>

                <div className="row g-2 mb-3">
                  <div className="col-12 col-md-6">
                    <label className="form-label small fw-semibold">
                      Nomor surat jalan pemasok
                    </label>
                    <input
                      className="form-control form-control-sm"
                      value={terima.nomorSuratJalan}
                      placeholder="dari kertas yang dibawa sopir"
                      onChange={(e) => setTerima({ ...terima, nomorSuratJalan: e.target.value })}
                    />
                  </div>
                  <div className="col-12 col-md-6">
                    <label className="form-label small fw-semibold">Catatan</label>
                    <input
                      className="form-control form-control-sm"
                      value={terima.catatan}
                      placeholder="mis. 2 dus penyok"
                      onChange={(e) => setTerima({ ...terima, catatan: e.target.value })}
                    />
                  </div>
                </div>

                <table className="table tabel-rapi table-sm align-middle">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th className="text-end">Sisa pesanan</th>
                      <th style={{ width: 130 }} className="text-end">
                        Datang
                      </th>
                      <th className="text-end">Nilai</th>
                    </tr>
                  </thead>
                  <tbody>
                    {terima.pembelian.baris
                      .filter((b) => b.sisaQty > 0)
                      .map((b) => (
                        <tr key={b.barisId}>
                          <td>{b.produk}</td>
                          <td className="text-end angka">
                            {angka(b.sisaQty, 2)} {b.satuanNama}
                          </td>
                          <td>
                            <input
                              type="number"
                              className="form-control form-control-sm angka text-end"
                              value={terima.qty[b.barisId] ?? 0}
                              min={0}
                              max={b.sisaQty}
                              onChange={(e) =>
                                setTerima({
                                  ...terima,
                                  qty: { ...terima.qty, [b.barisId]: e.target.value }
                                })
                              }
                            />
                          </td>
                          <td className="text-end angka">
                            {rupiah(Number(terima.qty[b.barisId] || 0) * Number(b.hargaSatuan))}
                          </td>
                        </tr>
                      ))}
                  </tbody>
                </table>

                <div className="d-flex justify-content-between pt-3 border-top">
                  <span className="fw-semibold">Hutang yang tercatat hari ini</span>
                  <span className="angka fw-bold fs-5">{rupiah(totalTerima)}</span>
                </div>
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setTerima(null)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpanTerima} disabled={totalTerima <= 0}>
                  Catat penerimaan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
