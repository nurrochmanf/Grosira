import { useEffect, useState } from 'react'
import { api, rupiah, angka, waktu, stokBertingkat } from '../lib/api'

export default function Stok() {
  const [produk, setProduk] = useState([])
  const [kunci, setKunci] = useState('')
  const [kartu, setKartu] = useState(null)
  const [modeOpname, setModeOpname] = useState(false)
  const [hitungan, setHitungan] = useState({})
  const [hasilOpname, setHasilOpname] = useState(null)
  const [galat, setGalat] = useState(null)

  useEffect(() => {
    const t = setTimeout(() => {
      api(`/api/produk?q=${encodeURIComponent(kunci)}&batas=100`)
        .then(setProduk)
        .catch((e) => setGalat(e.message))
    }, 200)
    return () => clearTimeout(t)
  }, [kunci])

  async function bukaKartu(p) {
    const data = await api(`/api/stok/kartu/${p.id}`)
    setKartu({ produk: p, baris: data })
  }

  async function simpanOpname() {
    const baris = Object.entries(hitungan)
      .filter(([, v]) => v !== '' && !Number.isNaN(Number(v)))
      .map(([produkId, v]) => ({ produkId, qtyFisik: Number(v) }))

    if (baris.length === 0) {
      setGalat('Belum ada barang yang dihitung.')
      return
    }

    try {
      const hasil = await api('/api/stok/opname', { method: 'POST', body: { baris } })
      setHasilOpname(hasil)
      setModeOpname(false)
      setHitungan({})
      setKunci((k) => k)
    } catch (e) {
      setGalat(e.message)
    }
  }

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 merek mb-0 me-auto">Stok</h1>
        {modeOpname ? (
          <>
            <button className="btn btn-oranye" onClick={simpanOpname}>
              Selesaikan opname
            </button>
            <button className="btn btn-outline-secondary" onClick={() => setModeOpname(false)}>
              Batal
            </button>
          </>
        ) : (
          <button className="btn btn-outline-primary" onClick={() => setModeOpname(true)}>
            Mulai opname
          </button>
        )}
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}

      {hasilOpname && (
        <div className="alert alert-success">
          <div className="fw-semibold">
            Opname {hasilOpname.nomor} selesai — selisih {hasilOpname.persenSelisih}% senilai{' '}
            {rupiah(hasilOpname.nilaiSelisihTotal)}
          </div>
          <ul className="small mb-0 mt-2">
            {hasilOpname.baris
              .filter((b) => b.selisih !== 0)
              .map((b) => (
                <li key={b.produk}>
                  {b.produk}: sistem {angka(b.qtySistem, 2)}, fisik {angka(b.qtyFisik, 2)}, selisih{' '}
                  {angka(b.selisih, 2)} ({rupiah(b.nilaiSelisih)})
                </li>
              ))}
          </ul>
        </div>
      )}

      <input
        className="form-control mb-3"
        placeholder="Cari nama atau kode barang"
        value={kunci}
        onChange={(e) => setKunci(e.target.value)}
      />

      <div className="kartu">
        <div className="table-responsive">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Barang</th>
                <th className="text-end">Stok</th>
                <th className="text-end">Titik pesan ulang</th>
                <th className="text-end">Harga pokok</th>
                <th className="text-end">Harga jual</th>
                {modeOpname && <th style={{ width: 150 }}>Hitungan fisik</th>}
                <th style={{ width: 110 }} />
              </tr>
            </thead>
            <tbody>
              {produk.map((p) => {
                const menipis = p.titikPesanUlang > 0 && p.stokDasar <= p.titikPesanUlang
                return (
                  <tr key={p.id}>
                    <td>
                      <div className="fw-semibold">{p.nama}</div>
                      <div className="small text-secondary">
                        {p.kode} · satuan dasar {p.satuanDasar}
                      </div>
                    </td>
                    <td className="text-end">
                      <div className="angka fw-semibold">
                        {stokBertingkat(p.stokDasar, p.satuan, p.satuanDasar)}
                        {menipis && <span className="badge text-bg-warning ms-1">menipis</span>}
                      </div>
                      <div className="small text-secondary angka">
                        {angka(p.stokDasar, 2)} {p.satuanDasar}
                      </div>
                    </td>
                    <td className="text-end angka text-secondary">{angka(p.titikPesanUlang)}</td>
                    <td className="text-end angka">{rupiah(p.hargaPokokRata)}</td>
                    <td className="text-end angka">{rupiah(p.hargaJualDasar)}</td>
                    {modeOpname && (
                      <td>
                        <input
                          type="number"
                          className="form-control form-control-sm angka"
                          placeholder={angka(p.stokDasar, 2)}
                          value={hitungan[p.id] ?? ''}
                          onChange={(e) =>
                            setHitungan({ ...hitungan, [p.id]: e.target.value })
                          }
                        />
                      </td>
                    )}
                    <td className="text-end">
                      <button className="btn btn-sm btn-link" onClick={() => bukaKartu(p)}>
                        Kartu stok
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </div>

      {kartu && (
        <div className="modal d-block" style={{ background: 'rgba(16,36,63,.5)' }}>
          <div className="modal-dialog modal-lg modal-dialog-scrollable">
            <div className="modal-content">
              <div className="modal-header">
                <h2 className="h6 modal-title">Kartu stok — {kartu.produk.nama}</h2>
                <button className="btn-close" onClick={() => setKartu(null)} />
              </div>
              <div className="modal-body p-0">
                <table className="table tabel-rapi mb-0">
                  <thead>
                    <tr>
                      <th>Waktu</th>
                      <th>Jenis</th>
                      <th>Referensi</th>
                      <th className="text-end">Masuk</th>
                      <th className="text-end">Keluar</th>
                      <th className="text-end">Saldo</th>
                    </tr>
                  </thead>
                  <tbody>
                    {kartu.baris.map((b, i) => (
                      <tr key={i}>
                        <td className="small">{waktu(b.waktu)}</td>
                        <td className="small">{b.jenis}</td>
                        <td className="small text-secondary">{b.referensiNomor || '—'}</td>
                        <td className="text-end angka">{b.qtyMasuk ? angka(b.qtyMasuk, 2) : ''}</td>
                        <td className="text-end angka">{b.qtyKeluar ? angka(b.qtyKeluar, 2) : ''}</td>
                        <td className="text-end angka fw-semibold">{angka(b.saldoDasar, 2)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  )
}
