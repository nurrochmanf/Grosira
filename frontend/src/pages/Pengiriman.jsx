import { useEffect, useState } from 'react'
import { api, rupiah, tanggal, waktu, angka } from '../lib/api'

const WARNA_STATUS = {
  Disiapkan: 'text-bg-secondary',
  Dikirim: 'text-bg-warning',
  Diterima: 'text-bg-success',
  Batal: 'text-bg-danger'
}

const LANGKAH_BERIKUT = { Disiapkan: 'Dikirim', Dikirim: 'Diterima' }

export default function Pengiriman() {
  const [daftar, setDaftar] = useState([])
  const [belumKirim, setBelumKirim] = useState([])
  const [saring, setSaring] = useState('')

  const [buat, setBuat] = useState(null)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [d, b] = await Promise.all([
        api(`/api/pengiriman${saring ? `?status=${saring}` : ''}`),
        api('/api/pengiriman/belum-kirim')
      ])
      setDaftar(d)
      setBelumKirim(b)
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [saring])

  async function bukaBuat(nota) {
    try {
      const sumber = await api(`/api/pengiriman/sumber/${nota.penjualanId}`)
      const sisa = sumber.baris.filter((b) => b.sisaQty > 0)
      if (sisa.length === 0) {
        setGalat('Seluruh barang pada nota ini sudah masuk surat jalan.')
        return
      }
      setBuat({
        sumber,
        alamatKirim: sumber.alamat || '',
        sopir: '',
        kendaraan: '',
        catatan: '',
        qty: Object.fromEntries(sisa.map((b) => [b.barisId, b.sisaQty]))
      })
      setGalat(null)
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpanBuat() {
    try {
      const hasil = await api('/api/pengiriman', {
        method: 'POST',
        body: {
          penjualanId: buat.sumber.penjualanId,
          tanggal: null,
          alamatKirim: buat.alamatKirim || null,
          sopir: buat.sopir || null,
          kendaraan: buat.kendaraan || null,
          catatan: buat.catatan || null,
          baris: Object.entries(buat.qty)
            .map(([barisId, qty]) => ({ barisId, qty: Number(qty) }))
            .filter((b) => b.qty > 0)
        }
      })
      setPesan(`Surat jalan ${hasil.nomor} dibuat. Cetak dan bawakan ke sopir.`)
      setBuat(null)
      setGalat(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function majukan(p) {
    const berikut = LANGKAH_BERIKUT[p.status]
    let penerima = null

    if (berikut === 'Diterima') {
      penerima = window.prompt(
        `Siapa yang menerima barang pada ${p.nomor}?\n\n` +
          'Nama ini yang menjadi bukti barang benar-benar sampai.'
      )
      if (penerima === null) return
      if (!penerima.trim()) {
        setGalat('Nama penerima wajib diisi.')
        return
      }
    }

    try {
      const hasil = await api(`/api/pengiriman/${p.id}/status`, {
        method: 'POST',
        body: { status: berikut, penerima, catatan: null }
      })
      setPesan(`Surat jalan ${hasil.nomor} sekarang berstatus ${hasil.status}.`)
      setGalat(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function batalkan(p) {
    const alasan = window.prompt(`Alasan pembatalan surat jalan ${p.nomor}?`)
    if (alasan === null) return
    if (!alasan.trim()) {
      setGalat('Alasan pembatalan wajib diisi.')
      return
    }
    try {
      await api(`/api/pengiriman/${p.id}/batal`, { method: 'POST', body: { alasan } })
      setPesan(`Surat jalan ${p.nomor} dibatalkan. Barangnya bisa dibuatkan surat jalan lain.`)
      setGalat(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  function cetak(p) {
    window.open(`#/surat-jalan/${p.id}`, '_blank')
  }

  return (
    <>
      <h1 className="h4 merek mb-3">Pengiriman</h1>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="kartu p-3 mb-3">
        <h2 className="h6 mb-1">Perlu diantar</h2>
        <p className="small text-secondary">
          Nota atas nama pelanggan yang barangnya belum seluruhnya dibuatkan surat jalan.
          Pembeli yang membawa barangnya sendiri dari toko tidak muncul di sini.
        </p>

        {belumKirim.length === 0 ? (
          <p className="small text-secondary mb-0">
            Tidak ada yang menunggu diantar. Semua nota sudah lengkap surat jalannya.
          </p>
        ) : (
          <div className="table-responsive">
            <table className="table tabel-rapi table-sm mb-0 align-middle">
              <thead>
                <tr>
                  <th>Nota</th>
                  <th>Pelanggan</th>
                  <th>Alamat</th>
                  <th className="text-end">Nilai</th>
                  <th style={{ width: 130 }} />
                </tr>
              </thead>
              <tbody>
                {belumKirim.map((n) => (
                  <tr key={n.penjualanId}>
                    <td className="fw-semibold">
                      {n.nomor}
                      <div className="text-secondary" style={{ fontSize: '.72rem' }}>
                        {waktu(n.waktu)}
                      </div>
                    </td>
                    <td>{n.pelanggan}</td>
                    <td className="small text-secondary">{n.alamat || '—'}</td>
                    <td className="text-end angka">{rupiah(n.total)}</td>
                    <td className="text-end">
                      <button className="btn btn-sm btn-oranye" onClick={() => bukaBuat(n)}>
                        Buat surat jalan
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="d-flex align-items-center mb-2">
        <h2 className="h6 mb-0 me-auto">Surat jalan</h2>
        <select
          className="form-select form-select-sm w-auto"
          value={saring}
          onChange={(e) => setSaring(e.target.value)}
        >
          <option value="">Semua status</option>
          <option value="Disiapkan">Disiapkan</option>
          <option value="Dikirim">Dikirim</option>
          <option value="Diterima">Diterima</option>
          <option value="Batal">Batal</option>
        </select>
      </div>

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Nomor</th>
                <th>Nota</th>
                <th>Pelanggan</th>
                <th>Sopir</th>
                <th>Tanggal</th>
                <th>Status</th>
                <th style={{ width: 210 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={7} className="text-center text-secondary py-4">
                    Belum ada surat jalan.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id}>
                  <td className="fw-semibold">{p.nomor}</td>
                  <td className="small">{p.nomorNota}</td>
                  <td>
                    {p.pelanggan || '—'}
                    {p.penerima && (
                      <div className="text-secondary" style={{ fontSize: '.72rem' }}>
                        diterima {p.penerima}
                      </div>
                    )}
                  </td>
                  <td className="small">
                    {p.sopir || '—'}
                    {p.kendaraan && (
                      <div className="text-secondary" style={{ fontSize: '.72rem' }}>
                        {p.kendaraan}
                      </div>
                    )}
                  </td>
                  <td className="small">{tanggal(p.tanggal)}</td>
                  <td>
                    <span className={`badge ${WARNA_STATUS[p.status]}`}>{p.status}</span>
                  </td>
                  <td className="text-end text-nowrap">
                    <button className="btn btn-sm btn-link p-0 me-3" onClick={() => cetak(p)}>
                      Cetak
                    </button>
                    {LANGKAH_BERIKUT[p.status] && (
                      <button
                        className="btn btn-sm btn-outline-primary me-2"
                        onClick={() => majukan(p)}
                      >
                        Tandai {LANGKAH_BERIKUT[p.status]}
                      </button>
                    )}
                    {p.status !== 'Diterima' && p.status !== 'Batal' && (
                      <button
                        className="btn btn-sm btn-link text-danger p-0"
                        onClick={() => batalkan(p)}
                      >
                        Batal
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {buat && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg">
            <div className="modal-content">
              <div className="modal-header">
                <div>
                  <h2 className="h6 modal-title mb-0">Surat jalan untuk {buat.sumber.nomor}</h2>
                  <div className="small text-secondary">{buat.sumber.pelanggan}</div>
                </div>
                <button className="btn-close" onClick={() => setBuat(null)} />
              </div>

              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <p className="small text-secondary">
                  Barang boleh diantar bertahap. Yang belum masuk surat jalan ini tetap tercatat
                  sebagai sisa dan bisa dibuatkan surat jalan berikutnya.
                </p>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Alamat pengiriman</label>
                  <textarea
                    className="form-control form-control-sm"
                    rows={2}
                    value={buat.alamatKirim}
                    onChange={(e) => setBuat({ ...buat, alamatKirim: e.target.value })}
                  />
                  <div className="form-text">
                    Disalin ke surat jalan ini, jadi tetap benar walau alamat pelanggan berubah nanti.
                  </div>
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-12 col-md-4">
                    <label className="form-label small fw-semibold">Sopir</label>
                    <input
                      className="form-control form-control-sm"
                      value={buat.sopir}
                      onChange={(e) => setBuat({ ...buat, sopir: e.target.value })}
                    />
                  </div>
                  <div className="col-12 col-md-4">
                    <label className="form-label small fw-semibold">Kendaraan</label>
                    <input
                      className="form-control form-control-sm"
                      placeholder="mis. B 1234 XY"
                      value={buat.kendaraan}
                      onChange={(e) => setBuat({ ...buat, kendaraan: e.target.value })}
                    />
                  </div>
                  <div className="col-12 col-md-4">
                    <label className="form-label small fw-semibold">Catatan</label>
                    <input
                      className="form-control form-control-sm"
                      value={buat.catatan}
                      onChange={(e) => setBuat({ ...buat, catatan: e.target.value })}
                    />
                  </div>
                </div>

                <table className="table tabel-rapi table-sm align-middle">
                  <thead>
                    <tr>
                      <th>Barang</th>
                      <th className="text-end">Belum diantar</th>
                      <th style={{ width: 130 }} className="text-end">
                        Dibawa sekarang
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {buat.sumber.baris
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
                              value={buat.qty[b.barisId] ?? 0}
                              min={0}
                              max={b.sisaQty}
                              onChange={(e) =>
                                setBuat({
                                  ...buat,
                                  qty: { ...buat.qty, [b.barisId]: e.target.value }
                                })
                              }
                            />
                          </td>
                        </tr>
                      ))}
                  </tbody>
                </table>
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBuat(null)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpanBuat}>
                  Buat surat jalan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
