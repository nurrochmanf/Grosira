import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, simpanSesi } from '../lib/api'

export default function Masuk() {
  const navigate = useNavigate()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [galat, setGalat] = useState(null)
  const [proses, setProses] = useState(false)

  async function kirim(e) {
    e.preventDefault()
    setGalat(null)
    setProses(true)
    try {
      const hasil = await api('/api/auth/masuk', {
        method: 'POST',
        body: { username, password }
      })
      simpanSesi(hasil.token, hasil.pengguna)
      navigate('/kasir')
    } catch (err) {
      setGalat(err.message)
    } finally {
      setProses(false)
    }
  }

  return (
    <div className="layar-masuk d-flex align-items-center justify-content-center p-3">
      <div className="w-100" style={{ maxWidth: 420 }}>
        <div className="text-center mb-4">
          <div className="merek text-white display-5">GROSIRA</div>
          <p className="text-white-50 mb-0">Satu sistem, seluruh operasional grosir terkendali.</p>
        </div>

        <div className="kartu p-4">
          <h1 className="h5 mb-3">Masuk ke sistem</h1>

          {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

          <form onSubmit={kirim}>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Nama pengguna</label>
              <input
                className="form-control"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                autoFocus
                required
              />
            </div>

            <div className="mb-3">
              <label className="form-label small fw-semibold">Sandi</label>
              <input
                type="password"
                className="form-control"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
            </div>

            <button className="btn btn-oranye w-100" disabled={proses}>
              {proses ? 'Memeriksa…' : 'Masuk'}
            </button>
          </form>

          <p className="text-secondary small mt-3 mb-0">
            Akun contoh: <code>pemilik</code> atau <code>kasir</code>, sandi <code>grosira123</code>.
          </p>
        </div>
      </div>
    </div>
  )
}
