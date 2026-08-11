import { useEffect, useState } from 'react'
import { api } from '../lib/api'

const KOSONG = { id: null, kode: '', nama: '', telepon: '', alamat: '', tempoHari: 0, aktif: true }

export default function Pemasok() {
  const [daftar, setDaftar] = useState([])
  const [buka, setBuka] = useState(false)
  const [form, setForm] = useState(KOSONG)
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      setDaftar(await api('/api/pemasok?termasukNonaktif=true'))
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
    setForm({ id: p.id, kode: p.kode, nama: p.nama, telepon: p.telepon || '', alamat: p.alamat || '',
      tempoHari: p.tempoHari, aktif: p.aktif })
    setGalat(null)
    setBuka(true)
  }

  async function simpan() {
    setGalat(null)
    if (!form.kode.trim() || !form.nama.trim()) {
      setGalat('Kode dan nama wajib diisi.')
      return
    }
    const body = {
      kode: form.kode.trim(), nama: form.nama.trim(), telepon: form.telepon || null,
      alamat: form.alamat || null, tempoHari: Number(form.tempoHari || 0), aktif: form.aktif
    }
    try {
      if (form.id) {
        await api(`/api/pemasok/${form.id}`, { method: 'PUT', body })
        setPesan(`Pemasok ${form.nama} diperbarui.`)
      } else {
        await api('/api/pemasok', { method: 'POST', body })
        setPesan(`Pemasok ${form.nama} ditambahkan.`)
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
        <h1 className="h4 merek mb-0 me-auto">Pemasok</h1>
        <button className="btn btn-oranye" onClick={bukaTambah}>
          Tambah pemasok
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
                <th>Telepon</th>
                <th>Tempo (hari)</th>
                <th>Status</th>
                <th style={{ width: 90 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={6} className="text-center text-secondary py-4">
                    Belum ada data pemasok.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id}>
                  <td className="fw-semibold">{p.kode}</td>
                  <td>{p.nama}</td>
                  <td>{p.telepon || '—'}</td>
                  <td className="angka">{p.tempoHari}</td>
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
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">{form.id ? 'Ubah pemasok' : 'Pemasok baru'}</h2>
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

                <label className="form-label small fw-semibold">Telepon</label>
                <input
                  className="form-control mb-3"
                  value={form.telepon}
                  onChange={(e) => setForm({ ...form, telepon: e.target.value })}
                />

                <label className="form-label small fw-semibold">Alamat</label>
                <textarea
                  className="form-control mb-3"
                  rows={2}
                  value={form.alamat}
                  onChange={(e) => setForm({ ...form, alamat: e.target.value })}
                />

                <label className="form-label small fw-semibold">Tempo pembayaran (hari)</label>
                <input
                  type="number"
                  min="0"
                  className="form-control mb-3 angka"
                  value={form.tempoHari}
                  onChange={(e) => setForm({ ...form, tempoHari: e.target.value })}
                />

                <div className="form-check">
                  <input
                    type="checkbox"
                    className="form-check-input"
                    id="pemasokAktif"
                    checked={form.aktif}
                    onChange={(e) => setForm({ ...form, aktif: e.target.checked })}
                  />
                  <label className="form-check-label small" htmlFor="pemasokAktif">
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
