import { useEffect, useState } from 'react'
import { api } from '../lib/api'

const KOSONG = { id: null, kode: '', nama: '', alamat: '', cabangId: '', aktif: true }

export default function Gudang() {
  const [daftar, setDaftar] = useState([])
  const [cabangList, setCabangList] = useState([])
  const [buka, setBuka] = useState(false)
  const [form, setForm] = useState(KOSONG)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      const [g, c] = await Promise.all([
        api('/api/gudang?termasukNonaktif=true'),
        api('/api/cabang')
      ])
      setDaftar(g)
      setCabangList(c)
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
  }, [])

  function bukaTambah() {
    setForm({ ...KOSONG, cabangId: cabangList[0]?.id || '' })
    setGalat(null)
    setBuka(true)
  }

  function bukaUbah(g) {
    setForm({ id: g.id, kode: g.kode, nama: g.nama, alamat: g.alamat || '', cabangId: g.cabangId, aktif: g.aktif })
    setGalat(null)
    setBuka(true)
  }

  async function simpan() {
    setGalat(null)
    if (!form.kode.trim() || !form.nama.trim() || !form.cabangId) {
      setGalat('Kode, nama, dan cabang wajib diisi.')
      return
    }
    const body = {
      kode: form.kode.trim(), nama: form.nama.trim(), alamat: form.alamat || null,
      cabangId: form.cabangId, aktif: form.aktif
    }
    try {
      if (form.id) {
        await api(`/api/gudang/${form.id}`, { method: 'PUT', body })
        setPesan(`Gudang ${form.nama} diperbarui.`)
      } else {
        await api('/api/gudang', { method: 'POST', body })
        setPesan(`Gudang ${form.nama} ditambahkan.`)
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
        <h1 className="h4 merek mb-0 me-auto">Gudang</h1>
        <button className="btn btn-oranye" onClick={bukaTambah}>
          Tambah gudang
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
                <th>Cabang</th>
                <th>Alamat</th>
                <th>Status</th>
                <th style={{ width: 90 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={6} className="text-center text-secondary py-4">
                    Belum ada data gudang.
                  </td>
                </tr>
              )}
              {daftar.map((g) => (
                <tr key={g.id}>
                  <td className="fw-semibold">{g.kode}</td>
                  <td>{g.nama}</td>
                  <td>{g.cabangNama}</td>
                  <td className="small text-secondary">{g.alamat || '—'}</td>
                  <td>
                    <span className={`badge ${g.aktif ? 'text-bg-success' : 'text-bg-secondary'}`}>
                      {g.aktif ? 'Aktif' : 'Nonaktif'}
                    </span>
                  </td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-outline-secondary" onClick={() => bukaUbah(g)}>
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
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">{form.id ? 'Ubah gudang' : 'Gudang baru'}</h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>
              <div className="modal-body">
                {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

                <label className="form-label small fw-semibold">Kode</label>
                <input
                  className="form-control mb-3"
                  value={form.kode}
                  onChange={(e) => setForm({ ...form, kode: e.target.value })}
                />

                <label className="form-label small fw-semibold">Nama</label>
                <input
                  className="form-control mb-3"
                  value={form.nama}
                  onChange={(e) => setForm({ ...form, nama: e.target.value })}
                />

                <label className="form-label small fw-semibold">Cabang</label>
                <select
                  className="form-select mb-3"
                  value={form.cabangId}
                  onChange={(e) => setForm({ ...form, cabangId: e.target.value })}
                >
                  <option value="">Pilih cabang</option>
                  {cabangList.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.nama}
                    </option>
                  ))}
                </select>

                <label className="form-label small fw-semibold">Alamat</label>
                <textarea
                  className="form-control mb-3"
                  rows={2}
                  value={form.alamat}
                  onChange={(e) => setForm({ ...form, alamat: e.target.value })}
                />

                <div className="form-check">
                  <input
                    type="checkbox"
                    className="form-check-input"
                    id="gudangAktif"
                    checked={form.aktif}
                    onChange={(e) => setForm({ ...form, aktif: e.target.checked })}
                  />
                  <label className="form-check-label small" htmlFor="gudangAktif">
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
