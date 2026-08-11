import { useEffect, useState } from 'react'
import { api, rupiah, angka, stokBertingkat } from '../lib/api'

const KOSONG = {
  id: null, kode: '', barcode: '', nama: '', kategoriId: '', satuanDasar: 'pcs',
  hargaJualDasar: 0, hargaMinimum: 0, titikPesanUlang: 0, aktif: true,
  satuan: [{ nama: 'pcs', faktor: 1, barcode: '', urutan: 1 }]
}

export default function Produk() {
  const [daftar, setDaftar] = useState([])
  const [kategoriList, setKategoriList] = useState([])
  const [kategoriBaru, setKategoriBaru] = useState('')
  const [buka, setBuka] = useState(false)
  const [form, setForm] = useState(KOSONG)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [p, k] = await Promise.all([
        api('/api/produk?batas=200&termasukNonaktif=true'),
        api('/api/kategori')
      ])
      setDaftar(p)
      setKategoriList(k)
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
  }, [])

  function bukaTambah() {
    setForm(KOSONG)
    setGalat(null)
    setBuka(true)
  }

  function bukaUbah(p) {
    setForm({
      id: p.id, kode: p.kode, barcode: p.barcode || '', nama: p.nama,
      kategoriId: p.kategoriId || '', satuanDasar: p.satuanDasar,
      hargaJualDasar: p.hargaJualDasar, hargaMinimum: p.hargaMinimum,
      titikPesanUlang: p.titikPesanUlang, aktif: p.aktif,
      satuan: p.satuan.length ? p.satuan.map((s) => ({ ...s })) : KOSONG.satuan
    })
    setGalat(null)
    setBuka(true)
  }

  function ubahSatuan(i, tambalan) {
    const salin = [...form.satuan]
    salin[i] = { ...salin[i], ...tambalan }
    setForm({ ...form, satuan: salin })
  }

  function tambahSatuan() {
    setForm({
      ...form,
      satuan: [...form.satuan, { nama: '', faktor: 1, barcode: '', urutan: form.satuan.length + 1 }]
    })
  }

  function hapusSatuan(i) {
    if (form.satuan.length <= 1) return
    setForm({ ...form, satuan: form.satuan.filter((_, j) => j !== i) })
  }

  async function tambahKategoriCepat() {
    if (!kategoriBaru.trim()) return
    try {
      const k = await api('/api/kategori', { method: 'POST', body: { nama: kategoriBaru.trim() } })
      setKategoriList([...kategoriList, k].sort((a, b) => a.nama.localeCompare(b.nama)))
      setForm({ ...form, kategoriId: k.id })
      setKategoriBaru('')
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpan() {
    setGalat(null)
    if (!form.kode.trim() || !form.nama.trim()) {
      setGalat('Kode dan nama wajib diisi.')
      return
    }
    if (form.satuan.some((s) => !s.nama.trim() || Number(s.faktor) <= 0)) {
      setGalat('Setiap satuan harus punya nama dan faktor konversi lebih besar dari 0.')
      return
    }

    const body = {
      kode: form.kode.trim(), barcode: form.barcode || null, nama: form.nama.trim(),
      kategoriId: form.kategoriId || null, satuanDasar: form.satuanDasar,
      hargaJualDasar: Number(form.hargaJualDasar || 0), hargaMinimum: Number(form.hargaMinimum || 0),
      titikPesanUlang: Number(form.titikPesanUlang || 0), aktif: form.aktif,
      satuan: form.satuan.map((s, i) => ({
        nama: s.nama.trim(), faktor: Number(s.faktor), barcode: s.barcode || null, urutan: i + 1
      }))
    }

    try {
      if (form.id) {
        await api(`/api/produk/${form.id}`, { method: 'PUT', body })
        setPesan(`Barang ${form.nama} diperbarui.`)
      } else {
        await api('/api/produk', { method: 'POST', body })
        setPesan(`Barang ${form.nama} ditambahkan.`)
      }
      setBuka(false)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Barang</h1>
        <button className="btn btn-oranye" onClick={bukaTambah}>
          Tambah barang
        </button>
      </div>

      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Kode</th>
                <th>Nama</th>
                <th>Kategori</th>
                <th>Satuan dasar</th>
                <th className="text-end">Harga jual</th>
                <th className="text-end">Stok</th>
                <th>Status</th>
                <th style={{ width: 90 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={8} className="text-center text-secondary py-4">
                    Belum ada data barang.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id}>
                  <td className="fw-semibold">{p.kode}</td>
                  <td>{p.nama}</td>
                  <td>{p.kategori || '—'}</td>
                  <td>{p.satuanDasar}</td>
                  <td className="text-end angka">{rupiah(p.hargaJualDasar)}</td>
                  <td className="text-end">
                    <div className="angka">{stokBertingkat(p.stokDasar, p.satuan, p.satuanDasar)}</div>
                    <div className="small text-secondary angka">
                      {angka(p.stokDasar, 2)} {p.satuanDasar}
                    </div>
                  </td>
                  <td>
                    <span className={`badge ${p.aktif ? 'text-bg-success' : 'text-bg-secondary'}`}>
                      {p.aktif ? 'Aktif' : 'Nonaktif'}
                    </span>
                  </td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-outline-secondary" onClick={() => bukaUbah(p)}>
                      Ubah
                    </button>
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
                <h2 className="h6 modal-title">{form.id ? 'Ubah barang' : 'Barang baru'}</h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>
              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Kode</label>
                    <input
                      className="form-control"
                      value={form.kode}
                      onChange={(e) => setForm({ ...form, kode: e.target.value })}
                    />
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Barcode utama</label>
                    <input
                      className="form-control"
                      value={form.barcode}
                      onChange={(e) => setForm({ ...form, barcode: e.target.value })}
                    />
                  </div>
                </div>

                <label className="form-label small fw-semibold">Nama</label>
                <input
                  className="form-control mb-3"
                  value={form.nama}
                  onChange={(e) => setForm({ ...form, nama: e.target.value })}
                />

                <div className="row g-2 mb-3">
                  <div className="col-8">
                    <label className="form-label small fw-semibold">Kategori</label>
                    <select
                      className="form-select"
                      value={form.kategoriId}
                      onChange={(e) => setForm({ ...form, kategoriId: e.target.value })}
                    >
                      <option value="">Tanpa kategori</option>
                      {kategoriList.map((k) => (
                        <option key={k.id} value={k.id}>
                          {k.nama}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-4">
                    <label className="form-label small fw-semibold">Satuan dasar</label>
                    <input
                      className="form-control"
                      value={form.satuanDasar}
                      onChange={(e) => setForm({ ...form, satuanDasar: e.target.value })}
                    />
                  </div>
                </div>

                <div className="input-group input-group-sm mb-3">
                  <input
                    className="form-control"
                    placeholder="Tambah kategori baru..."
                    value={kategoriBaru}
                    onChange={(e) => setKategoriBaru(e.target.value)}
                  />
                  <button className="btn btn-outline-secondary" type="button" onClick={tambahKategoriCepat}>
                    Tambah
                  </button>
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-4">
                    <label className="form-label small fw-semibold">Harga jual dasar</label>
                    <input
                      type="number"
                      className="form-control angka"
                      value={form.hargaJualDasar}
                      onChange={(e) => setForm({ ...form, hargaJualDasar: e.target.value })}
                    />
                  </div>
                  <div className="col-4">
                    <label className="form-label small fw-semibold">Harga minimum</label>
                    <input
                      type="number"
                      className="form-control angka"
                      value={form.hargaMinimum}
                      onChange={(e) => setForm({ ...form, hargaMinimum: e.target.value })}
                    />
                  </div>
                  <div className="col-4">
                    <label className="form-label small fw-semibold">Titik pesan ulang</label>
                    <input
                      type="number"
                      className="form-control angka"
                      value={form.titikPesanUlang}
                      onChange={(e) => setForm({ ...form, titikPesanUlang: e.target.value })}
                    />
                  </div>
                </div>

                <label className="form-label small fw-semibold">
                  Satuan &amp; konversi (faktor = jumlah satuan dasar per satuan ini)
                </label>
                <table className="table tabel-rapi align-middle mb-2">
                  <thead>
                    <tr>
                      <th>Nama satuan</th>
                      <th style={{ width: 120 }}>Faktor</th>
                      <th>Barcode</th>
                      <th style={{ width: 40 }} />
                    </tr>
                  </thead>
                  <tbody>
                    {form.satuan.map((s, i) => (
                      <tr key={i}>
                        <td>
                          <input
                            className="form-control form-control-sm"
                            value={s.nama}
                            onChange={(e) => ubahSatuan(i, { nama: e.target.value })}
                          />
                        </td>
                        <td>
                          <input
                            type="number"
                            min="0.0001"
                            step="any"
                            className="form-control form-control-sm angka"
                            value={s.faktor}
                            onChange={(e) => ubahSatuan(i, { faktor: e.target.value })}
                          />
                        </td>
                        <td>
                          <input
                            className="form-control form-control-sm"
                            value={s.barcode || ''}
                            onChange={(e) => ubahSatuan(i, { barcode: e.target.value })}
                          />
                        </td>
                        <td>
                          <button
                            className="btn btn-sm btn-link text-danger p-0"
                            onClick={() => hapusSatuan(i)}
                            disabled={form.satuan.length <= 1}
                          >
                            <i className="bi bi-x-lg" />
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
                <button className="btn btn-sm btn-outline-secondary mb-3" onClick={tambahSatuan}>
                  Tambah satuan
                </button>

                <div className="form-check">
                  <input
                    type="checkbox"
                    className="form-check-input"
                    id="produkAktif"
                    checked={form.aktif}
                    onChange={(e) => setForm({ ...form, aktif: e.target.checked })}
                  />
                  <label className="form-check-label small" htmlFor="produkAktif">
                    Aktif
                  </label>
                </div>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBuka(false)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpan}>
                  Simpan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
