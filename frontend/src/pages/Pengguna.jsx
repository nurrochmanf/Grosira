import { useEffect, useState } from 'react'
import { api, ambilPengguna } from '../lib/api'

const PERAN = ['Pemilik', 'Admin', 'Gudang', 'Kasir']

const KETERANGAN_PERAN = {
  Pemilik: 'Semua akses, termasuk laporan laba dan pembatalan nota.',
  Admin: 'Setara Pemilik untuk pekerjaan harian.',
  Gudang: 'Barang, stok, opname, pembelian, dan retur ke pemasok.',
  Kasir: 'Kasir, nota, shift, dan pencatatan pembayaran pelanggan.'
}

export default function Pengguna() {
  const saya = ambilPengguna()
  const penyelia = saya?.peran === 'Pemilik' || saya?.peran === 'Admin'

  const [daftar, setDaftar] = useState([])
  const [buka, setBuka] = useState(false)
  const [sunting, setSunting] = useState(null)
  const [sandiUntuk, setSandiUntuk] = useState(null)

  const [form, setForm] = useState({ nama: '', username: '', kataSandi: '', peran: 'Kasir', aktif: true })
  const [sandiBaru, setSandiBaru] = useState('')
  const [galat, setGalat] = useState(null)
  const [pesan, setPesan] = useState(null)

  async function muat() {
    try {
      setDaftar(await api('/api/pengguna?termasukNonaktif=true'))
    } catch (e) {
      setGalat(e.message)
    }
  }

  useEffect(() => {
    muat()
  }, [])

  function bukaTambah() {
    setForm({ nama: '', username: '', kataSandi: '', peran: 'Kasir', aktif: true })
    setBuka(true)
  }

  async function simpanBaru() {
    setGalat(null)
    try {
      const p = await api('/api/pengguna', { method: 'POST', body: form })
      setPesan(`Pengguna ${p.nama} dibuat sebagai ${p.peran}.`)
      setBuka(false)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpanSuntingan() {
    setGalat(null)
    try {
      const p = await api(`/api/pengguna/${sunting.id}`, {
        method: 'PUT',
        body: { nama: sunting.nama, peran: sunting.peran, aktif: sunting.aktif }
      })
      setPesan(`Perubahan untuk ${p.nama} tersimpan.`)
      setSunting(null)
      muat()
    } catch (e) {
      setGalat(e.message)
    }
  }

  async function simpanSandi() {
    setGalat(null)
    try {
      const hasil = await api(`/api/pengguna/${sandiUntuk.id}/sandi`, {
        method: 'POST',
        body: { kataSandiBaru: sandiBaru }
      })
      setPesan(hasil.pesan)
      setSandiUntuk(null)
      setSandiBaru('')
    } catch (e) {
      setGalat(e.message)
    }
  }

  if (!penyelia) {
    return (
      <>
        <h1 className="h4 merek mb-3">Pengguna</h1>
        <div className="kartu p-4 text-secondary">
          Hanya Pemilik dan Admin yang dapat mengelola pengguna.
        </div>
      </>
    )
  }

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 merek mb-0 me-auto">Pengguna</h1>
        <button className="btn btn-oranye" onClick={bukaTambah}>
          Tambah pengguna
        </button>
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

      <p className="small text-secondary">
        Pengguna tidak pernah dihapus, hanya dinonaktifkan — supaya nota lama tetap
        menunjuk ke nama kasir yang benar. Cabang: {saya?.cabangNama}.
      </p>

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Nama</th>
                <th>Peran</th>
                <th>Status</th>
                <th style={{ width: 220 }} />
              </tr>
            </thead>
            <tbody>
              {daftar.length === 0 && (
                <tr>
                  <td colSpan={4} className="text-center text-secondary py-4">
                    Belum ada pengguna.
                  </td>
                </tr>
              )}
              {daftar.map((p) => (
                <tr key={p.id} className={p.aktif ? '' : 'text-secondary'}>
                  <td>
                    <div className="fw-semibold">
                      {p.nama}
                      {p.id === saya?.id && (
                        <span className="badge text-bg-light text-secondary ms-2">Anda</span>
                      )}
                    </div>
                  </td>
                  <td>
                    <span className="badge text-bg-secondary">{p.peran}</span>
                    <div className="small text-secondary mt-1">{KETERANGAN_PERAN[p.peran]}</div>
                  </td>
                  <td>
                    <span className={`badge ${p.aktif ? 'text-bg-success' : 'text-bg-secondary'}`}>
                      {p.aktif ? 'Aktif' : 'Nonaktif'}
                    </span>
                  </td>
                  <td className="text-end">
                    <button
                      className="btn btn-sm btn-outline-secondary me-1"
                      onClick={() => setSunting({ ...p })}
                    >
                      Ubah
                    </button>
                    <button
                      className="btn btn-sm btn-outline-secondary"
                      onClick={() => {
                        setSandiUntuk(p)
                        setSandiBaru('')
                      }}
                    >
                      Ganti sandi
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* ---------- Tambah ---------- */}
      {buka && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Tambah pengguna</h2>
                <button className="btn-close" onClick={() => setBuka(false)} />
              </div>
              <div className="modal-body">
                <label className="form-label small fw-semibold">Nama lengkap</label>
                <input
                  className="form-control mb-3"
                  value={form.nama}
                  onChange={(e) => setForm({ ...form, nama: e.target.value })}
                  placeholder="Misal: Sari Wulandari"
                />

                <label className="form-label small fw-semibold">Nama pengguna untuk masuk</label>
                <input
                  className="form-control mb-1"
                  value={form.username}
                  onChange={(e) => setForm({ ...form, username: e.target.value })}
                  placeholder="sari"
                />
                <p className="small text-secondary mb-3">
                  Huruf kecil semua, minimal 3 huruf, dan tidak boleh sama dengan yang sudah ada.
                </p>

                <label className="form-label small fw-semibold">Sandi awal</label>
                <input
                  type="password"
                  className="form-control mb-1"
                  value={form.kataSandi}
                  onChange={(e) => setForm({ ...form, kataSandi: e.target.value })}
                />
                <p className="small text-secondary mb-3">Minimal 8 karakter.</p>

                <label className="form-label small fw-semibold">Peran</label>
                <select
                  className="form-select mb-1"
                  value={form.peran}
                  onChange={(e) => setForm({ ...form, peran: e.target.value })}
                >
                  {PERAN.map((r) => (
                    <option key={r} value={r}>
                      {r}
                    </option>
                  ))}
                </select>
                <p className="small text-secondary mb-0">{KETERANGAN_PERAN[form.peran]}</p>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setBuka(false)}>
                  Batal
                </button>
                <button
                  className="btn btn-oranye"
                  onClick={simpanBaru}
                  disabled={!form.nama.trim() || form.username.trim().length < 3 || form.kataSandi.length < 8}
                >
                  Simpan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Ubah ---------- */}
      {sunting && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Ubah {sunting.nama}</h2>
                <button className="btn-close" onClick={() => setSunting(null)} />
              </div>
              <div className="modal-body">
                <label className="form-label small fw-semibold">Nama lengkap</label>
                <input
                  className="form-control mb-3"
                  value={sunting.nama}
                  onChange={(e) => setSunting({ ...sunting, nama: e.target.value })}
                />

                <label className="form-label small fw-semibold">Peran</label>
                <select
                  className="form-select mb-1"
                  value={sunting.peran}
                  disabled={sunting.id === saya?.id}
                  onChange={(e) => setSunting({ ...sunting, peran: e.target.value })}
                >
                  {PERAN.map((r) => (
                    <option key={r} value={r}>
                      {r}
                    </option>
                  ))}
                </select>
                <p className="small text-secondary mb-3">{KETERANGAN_PERAN[sunting.peran]}</p>

                <div className="form-check">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    id="aktif"
                    checked={sunting.aktif}
                    disabled={sunting.id === saya?.id}
                    onChange={(e) => setSunting({ ...sunting, aktif: e.target.checked })}
                  />
                  <label className="form-check-label small" htmlFor="aktif">
                    Akun aktif dan boleh masuk
                  </label>
                </div>

                {sunting.id === saya?.id && (
                  <p className="small text-secondary mt-2 mb-0">
                    Peran dan status akun sendiri tidak bisa diubah dari sini, supaya tidak ada
                    yang tidak sengaja mengunci dirinya keluar.
                  </p>
                )}
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setSunting(null)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpanSuntingan} disabled={!sunting.nama.trim()}>
                  Simpan
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ---------- Ganti sandi ---------- */}
      {sandiUntuk && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Ganti sandi {sandiUntuk.nama}</h2>
                <button className="btn-close" onClick={() => setSandiUntuk(null)} />
              </div>
              <div className="modal-body">
                <label className="form-label small fw-semibold">Sandi baru</label>
                <input
                  type="password"
                  className="form-control mb-1"
                  value={sandiBaru}
                  onChange={(e) => setSandiBaru(e.target.value)}
                />
                <p className="small text-secondary mb-0">
                  Minimal 8 karakter. Sesi yang sudah berjalan tidak ikut terputus — orangnya
                  memakai sandi baru saat masuk berikutnya.
                </p>
              </div>
              <div className="modal-footer">
                <button className="btn btn-outline-secondary" onClick={() => setSandiUntuk(null)}>
                  Batal
                </button>
                <button className="btn btn-oranye" onClick={simpanSandi} disabled={sandiBaru.length < 8}>
                  Ganti sandi
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
