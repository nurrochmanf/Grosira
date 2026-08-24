import { useEffect, useMemo, useState } from 'react'
import { api, rupiah, angka, ambilPengguna } from '../lib/api'

const KOSONG = {
  id: null,
  satuanId: '',
  sasaran: 'umum', // umum | level | pelanggan
  levelHargaId: '',
  pelangganId: '',
  qtyMinSatuan: 1,
  hargaSatuan: 0,
  berlakuMulai: '',
  berlakuSampai: '',
  aktif: true
}

export default function Harga() {
  const pengguna = ambilPengguna()
  const bolehUbah = ['Pemilik', 'Admin'].includes(pengguna?.peran)

  const [produk, setProduk] = useState([])
  const [level, setLevel] = useState([])
  const [pelanggan, setPelanggan] = useState([])

  const [produkId, setProdukId] = useState('')
  const [aturan, setAturan] = useState([])
  const [simulasi, setSimulasi] = useState([])
  const [qtySimulasi, setQtySimulasi] = useState(1)
  const [pelangganSimulasi, setPelangganSimulasi] = useState('')

  const [form, setForm] = useState(KOSONG)
  const [buka, setBuka] = useState(false)
  const [bukaLevel, setBukaLevel] = useState(false)
  const [formLevel, setFormLevel] = useState({ id: null, nama: '', urutan: 0 })

  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  const brg = useMemo(() => produk.find((p) => p.id === produkId), [produk, produkId])

  useEffect(() => {
    Promise.all([
      api('/api/produk?batas=300'),
      api('/api/harga/level'),
      api('/api/pelanggan')
    ])
      .then(([p, l, c]) => {
        setProduk(p)
        setLevel(l)
        setPelanggan(c)
        if (p.length > 0) setProdukId(p[0].id)
      })
      .catch((e) => setGalat(e.message))
  }, [])

  useEffect(() => {
    if (!produkId) return
    muatAturan()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [produkId])

  // Pratinjau ikut berubah begitu aturannya berubah, supaya akibat sebuah
  // aturan terlihat di layar yang sama tempat aturannya diketik.
  useEffect(() => {
    if (!produkId) return
    const t = setTimeout(() => {
      const q = new URLSearchParams({ produkId, qty: String(qtySimulasi || 1) })
      if (pelangganSimulasi) q.set('pelangganId', pelangganSimulasi)
      api(`/api/harga/simulasi?${q}`).then(setSimulasi).catch(() => setSimulasi([]))
    }, 200)
    return () => clearTimeout(t)
  }, [produkId, qtySimulasi, pelangganSimulasi, aturan])

  async function muatAturan() {
    try {
      setAturan(await api(`/api/harga/aturan?produkId=${produkId}`))
    } catch (e) {
      setGalat(e.message)
    }
  }

  function bukaBaru() {
    setForm({ ...KOSONG, hargaSatuan: brg?.hargaJualDasar || 0 })
    setGalat(null)
    setBuka(true)
  }

  function bukaUbah(a) {
    setForm({
      id: a.id,
      satuanId: a.satuanId || '',
      sasaran: a.pelangganId ? 'pelanggan' : a.levelHargaId ? 'level' : 'umum',
      levelHargaId: a.levelHargaId || '',
      pelangganId: a.pelangganId || '',
      qtyMinSatuan: a.qtyMinSatuan,
      hargaSatuan: a.hargaSatuan,
      berlakuMulai: a.berlakuMulai || '',
      berlakuSampai: a.berlakuSampai || '',
      aktif: a.aktif
    })
    setGalat(null)
    setBuka(true)
  }

  async function simpan() {
    const isi = {
      produkId,
      satuanId: form.satuanId || null,
      levelHargaId: form.sasaran === 'level' ? form.levelHargaId || null : null,
      pelangganId: form.sasaran === 'pelanggan' ? form.pelangganId || null : null,
      qtyMinSatuan: Number(form.qtyMinSatuan || 0),
      hargaSatuan: Number(form.hargaSatuan || 0),
      berlakuMulai: form.berlakuMulai || null,
      berlakuSampai: form.berlakuSampai || null,
      aktif: form.aktif
    }

    try {
      if (form.id) {
        await api(`/api/harga/aturan/${form.id}`, { method: 'PUT', body: isi })
        setPesan('Aturan harga diperbarui.')
      } else {
        await api('/api/harga/aturan', { method: 'POST', body: isi })
        setPesan('Aturan harga ditambahkan.')
      }
      setBuka(false)
      setGalat(null)
      muatAturan()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function hapus(a) {
    if (!window.confirm('Hapus aturan harga ini?')) return
    try {
      await api(`/api/harga/aturan/${a.id}`, { method: 'DELETE' })
      setPesan('Aturan harga dihapus.')
      muatAturan()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpanLevel() {
    try {
      const isi = { nama: formLevel.nama, urutan: Number(formLevel.urutan || 0) }
      if (formLevel.id) await api(`/api/harga/level/${formLevel.id}`, { method: 'PUT', body: isi })
      else await api('/api/harga/level', { method: 'POST', body: isi })

      setLevel(await api('/api/harga/level'))
      setFormLevel({ id: null, nama: '', urutan: 0 })
      setPesan('Level harga tersimpan.')
      setGalat(null)
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function hapusLevel(l) {
    if (!window.confirm(`Hapus level "${l.nama}"?`)) return
    try {
      await api(`/api/harga/level/${l.id}`, { method: 'DELETE' })
      setLevel(await api('/api/harga/level'))
      setPesan(`Level "${l.nama}" dihapus.`)
    } catch (e) {
      setGalat(e.message)
    }
  }

  const satuanTerpilih = brg?.satuan?.find((s) => s.id === form.satuanId)
  const faktorForm = satuanTerpilih?.faktor || 1
  const setaraDasar = Number(form.hargaSatuan || 0) / (faktorForm || 1)
  const dibawahMinimum = brg?.hargaMinimum > 0 && setaraDasar < brg.hargaMinimum

  function sasaranTeks(a) {
    if (a.pelanggan) return `Khusus ${a.pelanggan}`
    if (a.levelHarga) return `Level ${a.levelHarga}`
    return 'Semua pelanggan'
  }

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Daftar harga</h1>
        {bolehUbah && (
          <>
            <button className="btn btn-outline-secondary me-2" onClick={() => setBukaLevel(true)}>
              Level harga
            </button>
            <button className="btn btn-oranye" onClick={bukaBaru} disabled={!produkId}>
              Aturan baru
            </button>
          </>
        )}
      </div>

      {galat && !buka && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      {!bolehUbah && (
        <div className="alert alert-secondary py-2 small">
          Anda bisa melihat daftar harga, tetapi hanya Pemilik dan Admin yang boleh mengubahnya.
        </div>
      )}

      <div className="kartu p-3 mb-3">
        <label className="form-label small fw-semibold">Barang</label>
        <select
          className="form-select"
          value={produkId}
          onChange={(e) => setProdukId(e.target.value)}
        >
          {produk.map((p) => (
            <option key={p.id} value={p.id}>
              {p.nama} · satuan dasar {p.satuanDasar}
            </option>
          ))}
        </select>

        {brg && (
          <div className="small text-secondary mt-2">
            Harga dasar {rupiah(brg.hargaJualDasar)} per {brg.satuanDasar}
            {brg.hargaMinimum > 0 && (
              <> · harga minimum {rupiah(brg.hargaMinimum)} per {brg.satuanDasar}</>
            )}
            {brg.satuan?.length > 0 && (
              <>
                {' '}· satuan jual:{' '}
                {brg.satuan.map((s) => `${s.nama} (${angka(s.faktor)} ${brg.satuanDasar})`).join(', ')}
              </>
            )}
          </div>
        )}
      </div>

      <div className="row g-3">
        <div className="col-12 col-xl-8">
          <div className="kartu">
            <div className="table-responsive">
              <table className="table tabel-rapi mb-0 align-middle">
                <thead>
                  <tr>
                    <th>Berlaku untuk</th>
                    <th>Satuan</th>
                    <th className="text-end">Mulai qty</th>
                    <th className="text-end">Harga</th>
                    <th className="text-end">Setara per {brg?.satuanDasar || 'satuan dasar'}</th>
                    <th>Periode</th>
                    <th>Status</th>
                    {bolehUbah && <th style={{ width: 90 }} />}
                  </tr>
                </thead>
                <tbody>
                  {aturan.length === 0 && (
                    <tr>
                      <td colSpan={bolehUbah ? 8 : 7} className="text-center text-secondary py-4">
                        Belum ada aturan harga untuk barang ini. Kasir akan memakai harga dasar
                        {brg ? ` ${rupiah(brg.hargaJualDasar)} per ${brg.satuanDasar}` : ''}.
                      </td>
                    </tr>
                  )}
                  {aturan.map((a) => (
                    <tr key={a.id} className={a.aktif ? '' : 'text-secondary'}>
                      <td>{sasaranTeks(a)}</td>
                      <td>
                        {a.satuanNama ? (
                          <span className="badge text-bg-primary">{a.satuanNama}</span>
                        ) : (
                          <span className="text-secondary small">semua satuan</span>
                        )}
                      </td>
                      <td className="text-end angka">
                        {angka(a.qtyMinSatuan, 2)} {a.satuanNama || a.satuanDasar}
                      </td>
                      <td className="text-end angka fw-semibold">{rupiah(a.hargaSatuan)}</td>
                      <td className="text-end angka text-secondary small">{rupiah(a.hargaDasar)}</td>
                      <td className="small">
                        {a.berlakuMulai || a.berlakuSampai
                          ? `${a.berlakuMulai || '…'} s/d ${a.berlakuSampai || '…'}`
                          : 'Tanpa batas'}
                      </td>
                      <td>
                        <span className={`badge ${a.aktif ? 'text-bg-success' : 'text-bg-secondary'}`}>
                          {a.aktif ? 'Aktif' : 'Nonaktif'}
                        </span>
                      </td>
                      {bolehUbah && (
                        <td className="text-end text-nowrap">
                          <button
                            className="btn btn-sm btn-link p-0 me-2"
                            onClick={() => bukaUbah(a)}
                          >
                            Ubah
                          </button>
                          <button
                            className="btn btn-sm btn-link text-danger p-0"
                            onClick={() => hapus(a)}
                          >
                            Hapus
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        <div className="col-12 col-xl-4">
          <div className="kartu p-3">
            <h2 className="h6 mb-1">Coba dulu</h2>
            <p className="small text-secondary">
              Harga yang akan keluar di kasir untuk tiap satuan. Ini pratinjau, tidak menyimpan apa pun.
            </p>

            <div className="row g-2 mb-3">
              <div className="col-4">
                <label className="form-label small fw-semibold">Beli</label>
                <input
                  type="number"
                  className="form-control form-control-sm angka"
                  value={qtySimulasi}
                  min={1}
                  onChange={(e) => setQtySimulasi(e.target.value)}
                />
              </div>
              <div className="col-8">
                <label className="form-label small fw-semibold">Sebagai</label>
                <select
                  className="form-select form-select-sm"
                  value={pelangganSimulasi}
                  onChange={(e) => setPelangganSimulasi(e.target.value)}
                >
                  <option value="">Pembeli umum</option>
                  {pelanggan.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.nama}
                      {p.levelHarga ? ` · ${p.levelHarga}` : ''}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <table className="table tabel-rapi table-sm mb-0 align-middle">
              <thead>
                <tr>
                  <th>Satuan</th>
                  <th className="text-end">Harga</th>
                  <th className="text-end">Per {brg?.satuanDasar || 'dasar'}</th>
                </tr>
              </thead>
              <tbody>
                {simulasi.map((s) => (
                  <tr key={s.satuanNama}>
                    <td>
                      {angka(s.qty)} {s.satuanNama}
                      <div className="text-secondary" style={{ fontSize: '.72rem' }}>
                        {s.sumber}
                        {s.kenaHargaMinimum && ' · ditahan harga minimum'}
                      </div>
                    </td>
                    <td className="text-end angka fw-semibold">{rupiah(s.hargaSatuan)}</td>
                    <td className="text-end angka text-secondary small">
                      {rupiah(s.hargaPerSatuanDasar)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>

            {simulasi.length > 1 && (
              <p className="small text-secondary mt-2 mb-0">
                Bandingkan kolom terakhir: itulah harga per {brg?.satuanDasar} untuk tiap satuan.
                Kalau membeli per dus tidak lebih murah daripada per pcs, aturannya belum
                berpengaruh.
              </p>
            )}
          </div>
        </div>
      </div>

      {buka && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">
                  {form.id ? 'Ubah aturan harga' : 'Aturan harga baru'}
                </h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>

              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <label className="form-label small fw-semibold">Berlaku untuk</label>
                <select
                  className="form-select mb-3"
                  value={form.sasaran}
                  onChange={(e) => setForm({ ...form, sasaran: e.target.value })}
                >
                  <option value="umum">Semua pelanggan</option>
                  <option value="level">Level harga tertentu</option>
                  <option value="pelanggan">Satu pelanggan tertentu</option>
                </select>

                {form.sasaran === 'level' && (
                  <select
                    className="form-select mb-3"
                    value={form.levelHargaId}
                    onChange={(e) => setForm({ ...form, levelHargaId: e.target.value })}
                  >
                    <option value="">Pilih level</option>
                    {level.map((l) => (
                      <option key={l.id} value={l.id}>
                        {l.nama}
                      </option>
                    ))}
                  </select>
                )}

                {form.sasaran === 'pelanggan' && (
                  <select
                    className="form-select mb-3"
                    value={form.pelangganId}
                    onChange={(e) => setForm({ ...form, pelangganId: e.target.value })}
                  >
                    <option value="">Pilih pelanggan</option>
                    {pelanggan.map((p) => (
                      <option key={p.id} value={p.id}>
                        {p.nama}
                      </option>
                    ))}
                  </select>
                )}

                <label className="form-label small fw-semibold">Satuan</label>
                <select
                  className="form-select"
                  value={form.satuanId}
                  onChange={(e) => setForm({ ...form, satuanId: e.target.value })}
                >
                  <option value="">Semua satuan (harga per {brg?.satuanDasar})</option>
                  {(brg?.satuan || []).map((s) => (
                    <option key={s.id} value={s.id}>
                      Hanya {s.nama} · 1 {s.nama} = {angka(s.faktor)} {brg?.satuanDasar}
                    </option>
                  ))}
                </select>
                <div className="form-text mb-3">
                  Pilih satuan tertentu bila membeli 1 dus memang berbeda harganya dengan
                  membeli isi dus itu satuan demi satuan.
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">
                      Mulai dari {satuanTerpilih?.nama || brg?.satuanDasar}
                    </label>
                    <input
                      type="number"
                      className="form-control angka"
                      value={form.qtyMinSatuan}
                      min={0}
                      onChange={(e) => setForm({ ...form, qtyMinSatuan: e.target.value })}
                    />
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">
                      Harga per {satuanTerpilih?.nama || brg?.satuanDasar}
                    </label>
                    <input
                      type="number"
                      className="form-control angka"
                      value={form.hargaSatuan}
                      onChange={(e) => setForm({ ...form, hargaSatuan: e.target.value })}
                    />
                  </div>
                </div>

                <div className={`alert py-2 small ${dibawahMinimum ? 'alert-warning' : 'alert-light'}`}>
                  Setara <strong>{rupiah(setaraDasar)}</strong> per {brg?.satuanDasar}.
                  {dibawahMinimum && (
                    <>
                      {' '}Ini di bawah harga minimum {rupiah(brg.hargaMinimum)} per {brg.satuanDasar},
                      jadi aturan ini akan ditolak saat disimpan.
                    </>
                  )}
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Berlaku mulai</label>
                    <input
                      type="date"
                      className="form-control"
                      value={form.berlakuMulai}
                      onChange={(e) => setForm({ ...form, berlakuMulai: e.target.value })}
                    />
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Sampai</label>
                    <input
                      type="date"
                      className="form-control"
                      value={form.berlakuSampai}
                      onChange={(e) => setForm({ ...form, berlakuSampai: e.target.value })}
                    />
                  </div>
                </div>

                <div className="form-check">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    id="aturanAktif"
                    checked={form.aktif}
                    onChange={(e) => setForm({ ...form, aktif: e.target.checked })}
                  />
                  <label className="form-check-label small" htmlFor="aturanAktif">
                    Aktif
                  </label>
                </div>
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBuka(false)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpan}>
                  Simpan aturan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {bukaLevel && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Level harga</h2>
                <button className="btn-close" onClick={() => setBukaLevel(false)} />
              </div>

              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <table className="table tabel-rapi table-sm align-middle">
                  <thead>
                    <tr>
                      <th>Nama</th>
                      <th className="text-end">Urutan</th>
                      <th className="text-end">Dipakai</th>
                      <th style={{ width: 90 }} />
                    </tr>
                  </thead>
                  <tbody>
                    {level.map((l) => (
                      <tr key={l.id}>
                        <td>{l.nama}</td>
                        <td className="text-end angka">{l.urutan}</td>
                        <td className="text-end angka">{l.jumlahAturan} aturan</td>
                        <td className="text-end text-nowrap">
                          <button
                            className="btn btn-sm btn-link p-0 me-2"
                            onClick={() => setFormLevel({ id: l.id, nama: l.nama, urutan: l.urutan })}
                          >
                            Ubah
                          </button>
                          <button
                            className="btn btn-sm btn-link text-danger p-0"
                            onClick={() => hapusLevel(l)}
                          >
                            Hapus
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                <div className="row g-2 align-items-end border-top pt-3">
                  <div className="col-7">
                    <label className="form-label small fw-semibold">
                      {formLevel.id ? 'Ubah nama level' : 'Level baru'}
                    </label>
                    <input
                      className="form-control form-control-sm"
                      value={formLevel.nama}
                      placeholder="mis. Agen"
                      onChange={(e) => setFormLevel({ ...formLevel, nama: e.target.value })}
                    />
                  </div>
                  <div className="col-3">
                    <label className="form-label small fw-semibold">Urutan</label>
                    <input
                      type="number"
                      className="form-control form-control-sm angka"
                      value={formLevel.urutan}
                      onChange={(e) => setFormLevel({ ...formLevel, urutan: e.target.value })}
                    />
                  </div>
                  <div className="col-2">
                    <button
                      className="btn btn-sm btn-oranye w-100"
                      onClick={simpanLevel}
                      disabled={!formLevel.nama.trim()}
                    >
                      Simpan
                    </button>
                  </div>
                </div>
              </div>

              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBukaLevel(false)}>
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
