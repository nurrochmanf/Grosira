import { useEffect, useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { ambilPengguna, keluar } from '../lib/api'
import { bacaAntrean, pasangSinkronOtomatis, kirimAntrean } from '../lib/antrean'

const MENU = [
  { ke: '/kasir', label: 'Kasir', ikon: 'bi-upc-scan' },
  { ke: '/nota', label: 'Nota', ikon: 'bi-receipt' },
  { ke: '/shift', label: 'Shift', ikon: 'bi-cash-coin' },
  { ke: '/retur', label: 'Retur', ikon: 'bi-arrow-return-left' },
  { ke: '/dasbor', label: 'Dasbor', ikon: 'bi-speedometer2' },
  { ke: '/stok', label: 'Stok', ikon: 'bi-boxes' },
  { ke: '/gudang', label: 'Gudang', ikon: 'bi-building' },
  { ke: '/produk', label: 'Barang', ikon: 'bi-box-seam' },
  { ke: '/pelanggan', label: 'Pelanggan', ikon: 'bi-people' },
  { ke: '/pemasok', label: 'Pemasok', ikon: 'bi-truck-front' },
  { ke: '/pembelian', label: 'Pembelian', ikon: 'bi-truck' },
  { ke: '/pengiriman', label: 'Pengiriman', ikon: 'bi-box-arrow-right' },
  { ke: '/harga', label: 'Harga', ikon: 'bi-tags' },
  { ke: '/piutang', label: 'Piutang', ikon: 'bi-journal-text' },
  { ke: '/hutang', label: 'Hutang', ikon: 'bi-cash-stack' },
  { ke: '/laporan', label: 'Laporan', ikon: 'bi-graph-up' },
  // Hanya penyelia; disaring saat menyusun menu, bukan disembunyikan lewat CSS.
  { ke: '/pengguna', label: 'Pengguna', ikon: 'bi-person-gear', peran: ['Pemilik', 'Admin'] }
]

export default function Kerangka() {
  const navigate = useNavigate()
  const pengguna = ambilPengguna()
  const menu = MENU.filter((m) => !m.peran || m.peran.includes(pengguna?.peran))
  const [daring, setDaring] = useState(navigator.onLine)
  const [antrean, setAntrean] = useState(bacaAntrean().length)
  const [kabar, setKabar] = useState(null)

  useEffect(() => {
    const naik = () => setDaring(true)
    const turun = () => setDaring(false)
    const hitung = (e) => setAntrean(e.detail)

    window.addEventListener('online', naik)
    window.addEventListener('offline', turun)
    window.addEventListener('grosira:antrean', hitung)

    const lepas = pasangSinkronOtomatis((hasil) => {
      setAntrean(bacaAntrean().length)
      if (hasil.terkirim > 0) setKabar(`${hasil.terkirim} nota tersimpan ke server.`)
    })

    return () => {
      window.removeEventListener('online', naik)
      window.removeEventListener('offline', turun)
      window.removeEventListener('grosira:antrean', hitung)
      lepas()
    }
  }, [])

  async function sinkronSekarang() {
    try {
      const hasil = await kirimAntrean()
      setAntrean(bacaAntrean().length)
      setKabar(
        hasil.gagal.length > 0
          ? `${hasil.terkirim} nota terkirim, ${hasil.gagal.length} nota perlu diperiksa.`
          : `${hasil.terkirim} nota tersimpan ke server.`
      )
    } catch (e) {
      setKabar(e.message)
    }
  }

  function akhiriSesi() {
    keluar()
    navigate('/masuk')
  }

  return (
    <div className="d-flex">
      <aside className="sisi d-none d-lg-flex flex-column p-3">
        <div className="text-white merek fs-4 px-2 mb-1">GROSIRA</div>
        <div className="text-white-50 small px-2 mb-4">{pengguna?.cabangNama}</div>

        <nav className="nav flex-column gap-1">
          {menu.map((m) => (
            <NavLink
              key={m.ke}
              to={m.ke}
              className={({ isActive }) => 'nav-link' + (isActive ? ' aktif' : '')}
            >
              <i className={`bi ${m.ikon} me-2`} />
              {m.label}
            </NavLink>
          ))}
        </nav>

        <div className="mt-auto pt-3 border-top border-secondary border-opacity-25">
          <div className="text-white small fw-semibold">{pengguna?.nama}</div>
          <div className="text-white-50 small mb-2">{pengguna?.peran}</div>
          <button className="btn btn-sm btn-outline-light w-100" onClick={akhiriSesi}>
            Keluar
          </button>
        </div>
      </aside>

      <main className="flex-grow-1 min-vw-0">
        <header className="bg-white border-bottom px-3 px-lg-4 py-2 d-flex align-items-center gap-3">
          <span className="d-lg-none merek text-dark">GROSIRA</span>

          <div className="ms-auto d-flex align-items-center gap-2">
            {antrean > 0 && (
              <button className="btn btn-sm btn-outline-secondary" onClick={sinkronSekarang}>
                <i className="bi bi-arrow-repeat me-1" />
                {antrean} nota menunggu kirim
              </button>
            )}
            <span className={`badge ${daring ? 'text-bg-success' : 'lencana-offline'}`}>
              {daring ? 'Terhubung' : 'Offline'}
            </span>
          </div>
        </header>

        {kabar && (
          <div className="alert alert-info alert-dismissible rounded-0 mb-0 py-2 small">
            {kabar}
            <button className="btn-close" onClick={() => setKabar(null)} />
          </div>
        )}

        <div className="p-3 p-lg-4">
          <Outlet />
        </div>

        <nav className="d-lg-none fixed-bottom bg-white border-top d-flex justify-content-around py-1">
          {menu.slice(0, 5).map((m) => (
            <NavLink
              key={m.ke}
              to={m.ke}
              className={({ isActive }) =>
                'text-center small text-decoration-none px-2 ' +
                (isActive ? 'text-warning fw-semibold' : 'text-secondary')
              }
            >
              <i className={`bi ${m.ikon} d-block fs-5`} />
              {m.label}
            </NavLink>
          ))}
        </nav>
      </main>
    </div>
  )
}
