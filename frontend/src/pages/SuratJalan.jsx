import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, angka, tanggal } from '../lib/api'

/**
 * Surat jalan untuk dicetak di kertas biasa, bukan printer struk.
 *
 * Ukuran halamannya diatur di sini dan bukan di gaya.css karena berkas itu
 * sudah memaksa @page 80mm untuk struk kasir. Aturan yang ditulis belakangan
 * inilah yang menang, sehingga satu aplikasi bisa mencetak ke dua jenis
 * kertas tanpa keduanya saling menimpa.
 */
const GAYA_CETAK = `
@page { size: A5 portrait; margin: 10mm; }
.surat-jalan { max-width: 148mm; margin: 0 auto; padding: 10mm; color: #000; background: #fff; }
.surat-jalan table { width: 100%; border-collapse: collapse; }
.surat-jalan th, .surat-jalan td { border: 1px solid #000; padding: 4px 6px; font-size: 12px; }
.surat-jalan th { background: #f1f1f1; text-align: left; }
.surat-jalan .tanpa-garis td { border: none; padding: 1px 0; }
.surat-jalan .ttd { margin-top: 18mm; display: flex; justify-content: space-between; }
.surat-jalan .ttd div { width: 45%; text-align: center; font-size: 12px; }
.surat-jalan .garis-ttd { margin-top: 16mm; border-top: 1px solid #000; padding-top: 3px; }
`

export default function SuratJalan() {
  const { id } = useParams()
  const [sj, setSj] = useState(null)
  const [galat, setGalat] = useState(null)

  useEffect(() => {
    api(`/api/pengiriman/${id}`).then(setSj).catch((e) => setGalat(e.message))
  }, [id])

  useEffect(() => {
    if (!sj) return
    const t = setTimeout(() => window.print(), 400)
    return () => clearTimeout(t)
  }, [sj])

  if (galat) return <div className="p-3 text-danger small">{galat}</div>
  if (!sj) return <div className="p-3 text-secondary small">Memuat surat jalan...</div>

  return (
    <>
      <style>{GAYA_CETAK}</style>

      <div className="surat-jalan">
        <div style={{ textAlign: 'center', marginBottom: '6mm' }}>
          <div style={{ fontWeight: 700, fontSize: 16 }}>{sj.cabang}</div>
          <div style={{ fontWeight: 700, letterSpacing: 2 }}>SURAT JALAN</div>
          <div style={{ fontSize: 12 }}>{sj.nomor}</div>
        </div>

        <table className="tanpa-garis" style={{ marginBottom: '5mm' }}>
          <tbody>
            <tr>
              <td style={{ width: '18%' }}>Tanggal</td>
              <td style={{ width: '32%' }}>: {tanggal(sj.tanggal)}</td>
              <td style={{ width: '18%' }}>Nota</td>
              <td>: {sj.nomorNota}</td>
            </tr>
            <tr>
              <td>Kepada</td>
              <td>: {sj.pelanggan || '—'}</td>
              <td>Telepon</td>
              <td>: {sj.telepon || '—'}</td>
            </tr>
            <tr>
              <td>Alamat</td>
              <td colSpan={3}>: {sj.alamatKirim || '—'}</td>
            </tr>
            <tr>
              <td>Sopir</td>
              <td>: {sj.sopir || '—'}</td>
              <td>Kendaraan</td>
              <td>: {sj.kendaraan || '—'}</td>
            </tr>
          </tbody>
        </table>

        <table>
          <thead>
            <tr>
              <th style={{ width: '8%' }}>No</th>
              <th>Nama barang</th>
              <th style={{ width: '25%', textAlign: 'right' }}>Jumlah</th>
            </tr>
          </thead>
          <tbody>
            {sj.baris.map((b, i) => (
              <tr key={i}>
                <td>{i + 1}</td>
                <td>{b.produk}</td>
                <td style={{ textAlign: 'right' }}>
                  {angka(b.qty, 2)} {b.satuanNama}
                </td>
              </tr>
            ))}
          </tbody>
        </table>

        {sj.catatan && (
          <div style={{ fontSize: 12, marginTop: '3mm' }}>Catatan: {sj.catatan}</div>
        )}

        {/* Harga sengaja tidak dicetak. Surat jalan dibawa sopir dan dibaca
            siapa saja di jalan; yang perlu dibuktikan di sini adalah barangnya
            sampai, bukan berapa harganya. */}
        <div style={{ fontSize: 11, marginTop: '3mm', fontStyle: 'italic' }}>
          Barang diperiksa dan diterima dalam keadaan baik dan sesuai jumlah di atas.
        </div>

        <div className="ttd">
          <div>
            Hormat kami,
            <div className="garis-ttd">Petugas pengirim</div>
          </div>
          <div>
            Penerima,
            <div className="garis-ttd">{sj.penerima || 'Nama terang & tanda tangan'}</div>
          </div>
        </div>

        <div className="no-print" style={{ marginTop: '8mm', textAlign: 'center' }}>
          <button className="btn btn-sm btn-outline-secondary" onClick={() => window.print()}>
            Cetak ulang
          </button>
        </div>
      </div>
    </>
  )
}
