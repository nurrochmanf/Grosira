import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, rupiah, angka, waktu, ambilPengguna } from '../lib/api'

export default function Struk() {
  const { id } = useParams()
  const [nota, setNota] = useState(null)
  const [galat, setGalat] = useState(null)
  const pengguna = ambilPengguna()

  useEffect(() => {
    api(`/api/penjualan/${id}`).then(setNota).catch((e) => setGalat(e.message))
  }, [id])

  useEffect(() => {
    if (!nota) return
    const t = setTimeout(() => window.print(), 300)
    return () => clearTimeout(t)
  }, [nota])

  if (galat) return <div className="p-3 text-danger small">{galat}</div>
  if (!nota) return <div className="p-3 text-secondary small">Memuat nota...</div>

  return (
    <div className="struk">
      <div className="text-center mb-2">
        <div className="fw-bold">{pengguna?.cabangNama || 'GROSIRA'}</div>
        <div>{nota.nomor}</div>
        <div>{waktu(nota.waktu)}</div>
      </div>
      <hr />
      <div>Kasir: {nota.kasir}</div>
      {nota.pelanggan && <div>Pelanggan: {nota.pelanggan}</div>}
      <hr />
      {nota.baris.map((b, i) => (
        <div key={i} className="mb-1">
          <div>{b.produk}</div>
          <div className="d-flex justify-content-between">
            <span>
              {angka(b.qty, 2)} {b.satuanNama} x {rupiah(b.hargaSatuan)}
            </span>
            <span>{rupiah(b.subtotal)}</span>
          </div>
        </div>
      ))}
      <hr />
      <div className="d-flex justify-content-between">
        <span>Subtotal</span>
        <span>{rupiah(nota.subtotal)}</span>
      </div>
      {nota.diskon > 0 && (
        <div className="d-flex justify-content-between">
          <span>Diskon</span>
          <span>-{rupiah(nota.diskon)}</span>
        </div>
      )}
      <div className="d-flex justify-content-between fw-bold">
        <span>Total</span>
        <span>{rupiah(nota.total)}</span>
      </div>
      <div className="d-flex justify-content-between">
        <span>Bayar ({nota.metodeBayar})</span>
        <span>{rupiah(nota.dibayar)}</span>
      </div>
      <div className="d-flex justify-content-between">
        <span>Kembali</span>
        <span>{rupiah(nota.kembalian)}</span>
      </div>
      <hr />
      <div className="text-center small">Terima kasih atas kunjungan Anda</div>

      <div className="no-print text-center mt-3">
        <button className="btn btn-sm btn-oranye" onClick={() => window.print()}>
          Cetak
        </button>
        <button className="btn btn-sm btn-outline-secondary ms-2" onClick={() => window.close()}>
          Tutup
        </button>
      </div>
    </div>
  )
}
