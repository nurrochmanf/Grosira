import { useEffect, useMemo, useRef, useState } from 'react'
import { api, rupiah, angka } from '../lib/api'
import { tambahKeAntrean, buatKunciNota } from '../lib/antrean'

const METODE = ['Tunai', 'QRIS', 'Transfer', 'Tempo']

export default function Kasir() {
  const [kunci, setKunci] = useState('')
  const [hasilCari, setHasilCari] = useState([])
  const [keranjang, setKeranjang] = useState([])
  const [pelangganList, setPelangganList] = useState([])
  const [pelangganId, setPelangganId] = useState('')
  const [metode, setMetode] = useState('Tunai')
  const [dibayar, setDibayar] = useState('')
  const [diskon, setDiskon] = useState('')
  const [pesan, setPesan] = useState(null)
  const [galat, setGalat] = useState(null)
  const [notaTerakhir, setNotaTerakhir] = useState(null)
  const kotakCari = useRef(null)

  useEffect(() => {
    api('/api/pelanggan').then(setPelangganList).catch(() => {})
  }, [])

  // Pencarian barang; barcode yang cocok persis langsung masuk keranjang.
  useEffect(() => {
    if (kunci.trim().length < 2) {
      setHasilCari([])
      return
    }
    const timer = setTimeout(async () => {
      try {
        const data = await api(`/api/produk?q=${encodeURIComponent(kunci.trim())}`)
        if (data.length === 1 && data[0].barcode === kunci.trim()) {
          tambah(data[0])
          setKunci('')
          setHasilCari([])
        } else {
          setHasilCari(data)
        }
      } catch (e) {
        setGalat(e.message)
      }
    }, 220)
    return () => clearTimeout(timer)
  }, [kunci])

  // Harga dihitung ulang setiap kuantitas, satuan, atau pelanggan berubah.
  useEffect(() => {
    keranjang.forEach((baris, i) => {
      if (baris.hargaManual) return
      api('/api/penjualan/cek-harga', {
        method: 'POST',
        body: {
          produkId: baris.produkId,
          qty: baris.qty,
          satuanNama: baris.satuanNama,
          pelangganId: pelangganId || null
        }
      })
        .then((h) => {
          setKeranjang((lama) => {
            const salin = [...lama]
            if (!salin[i] || salin[i].produkId !== baris.produkId) return lama
            salin[i] = { ...salin[i], hargaSatuan: h.hargaSatuan, sumberHarga: h.sumber }
            return salin
          })
        })
        .catch(() => {})
    })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pelangganId, keranjang.map((b) => `${b.produkId}:${b.qty}:${b.satuanNama}`).join('|')])

  function tambah(produk) {
    const satuan = produk.satuan?.[0]?.nama || produk.satuanDasar
    setKeranjang((lama) => {
      const adaIdx = lama.findIndex((b) => b.produkId === produk.id && b.satuanNama === satuan)
      if (adaIdx >= 0) {
        const salin = [...lama]
        salin[adaIdx] = { ...salin[adaIdx], qty: salin[adaIdx].qty + 1 }
        return salin
      }
      return [
        ...lama,
        {
          produkId: produk.id,
          nama: produk.nama,
          satuanNama: satuan,
          daftarSatuan: produk.satuan?.length ? produk.satuan : [{ nama: produk.satuanDasar, faktor: 1 }],
          qty: 1,
          hargaSatuan: produk.hargaJualDasar,
          hargaManual: false,
          diskonBaris: 0,
          stokDasar: produk.stokDasar,
          satuanDasar: produk.satuanDasar,
          sumberHarga: 'Dasar'
        }
      ]
    })
    kotakCari.current?.focus()
  }

  function ubahBaris(i, tambalan) {
    setKeranjang((lama) => {
      const salin = [...lama]
      salin[i] = { ...salin[i], ...tambalan }
      return salin
    })
  }

  const subtotal = useMemo(
    () => keranjang.reduce((t, b) => t + b.qty * b.hargaSatuan - Number(b.diskonBaris || 0), 0),
    [keranjang]
  )
  const total = Math.max(0, subtotal - Number(diskon || 0))
  const kembalian = Math.max(0, Number(dibayar || 0) - total)

  function bersihkan() {
    setKeranjang([])
    setDibayar('')
    setDiskon('')
    setMetode('Tunai')
    setPelangganId('')
    kotakCari.current?.focus()
  }

  async function simpanNota() {
    setGalat(null)
    setPesan(null)

    if (keranjang.length === 0) {
      setGalat('Keranjang masih kosong.')
      return
    }
    if (metode === 'Tempo' && !pelangganId) {
      setGalat('Penjualan tempo harus memilih pelanggan.')
      return
    }
    if (metode !== 'Tempo' && Number(dibayar || 0) < total) {
      setGalat(`Pembayaran kurang ${rupiah(total - Number(dibayar || 0))}.`)
      return
    }

    const permintaan = {
      pelangganId: pelangganId || null,
      metodeBayar: metode,
      diskon: Number(diskon || 0),
      dibayar: metode === 'Tempo' ? 0 : Number(dibayar || 0),
      idempotencyKey: buatKunciNota(),
      waktuPerangkat: new Date().toISOString(),
      baris: keranjang.map((b) => ({
        produkId: b.produkId,
        satuanNama: b.satuanNama,
        qty: Number(b.qty),
        hargaSatuanManual: b.hargaManual ? Number(b.hargaSatuan) : null,
        diskonBaris: Number(b.diskonBaris || 0)
      }))
    }

    if (!navigator.onLine) {
      const jumlah = tambahKeAntrean(permintaan)
      setPesan(`Internet putus. Nota disimpan di perangkat (${jumlah} menunggu kirim) dan akan terkirim otomatis.`)
      setNotaTerakhir({ nomor: 'Menunggu kirim', total, kembalian })
      bersihkan()
      return
    }

    // Dibuka sebelum await supaya browser tidak menganggapnya popup dan memblokirnya.
    const jendela = window.open('', '_blank', 'width=380,height=650')

    try {
      const hasil = await api('/api/penjualan', { method: 'POST', body: permintaan })
      setNotaTerakhir({ nomor: hasil.nomor, total: hasil.total, kembalian: hasil.kembalian })
      setPesan(`Nota ${hasil.nomor} tersimpan.`)
      bersihkan()
      if (jendela) {
        jendela.location.href = `${window.location.origin}${window.location.pathname}#/struk/${hasil.id}`
      }
    } catch (e) {
      if (jendela) jendela.close()
      setGalat(e.message)
    }
  }

  return (
    <div className="row g-3">
      <div className="col-12 col-xl-7">
        <div className="kartu p-3 mb-3">
          <label className="form-label small fw-semibold">Cari barang atau pindai barcode</label>
          <input
            ref={kotakCari}
            className="form-control form-control-lg"
            placeholder="Nama barang, kode, atau barcode"
            value={kunci}
            onChange={(e) => setKunci(e.target.value)}
            autoFocus
          />

          {hasilCari.length > 0 && (
            <div className="hasil-cari border rounded mt-2">
              {hasilCari.map((p) => (
                <div
                  key={p.id}
                  className="item d-flex justify-content-between align-items-center px-3 py-2 border-bottom"
                  onClick={() => {
                    tambah(p)
                    setKunci('')
                    setHasilCari([])
                  }}
                >
                  <div>
                    <div className="fw-semibold">{p.nama}</div>
                    <div className="small text-secondary">
                      {p.kode} · stok {angka(p.stokDasar, 2)} {p.satuanDasar}
                    </div>
                  </div>
                  <div className="angka fw-semibold">{rupiah(p.hargaJualDasar)}</div>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="kartu">
          <table className="table tabel-rapi mb-0 align-middle">
            <thead>
              <tr>
                <th>Barang</th>
                <th style={{ width: 110 }}>Satuan</th>
                <th style={{ width: 90 }}>Qty</th>
                <th style={{ width: 130 }}>Harga</th>
                <th style={{ width: 120 }} className="text-end">Subtotal</th>
                <th style={{ width: 40 }} />
              </tr>
            </thead>
            <tbody>
              {keranjang.length === 0 && (
                <tr>
                  <td colSpan={6} className="text-center text-secondary py-5">
                    Pindai barcode atau cari nama barang untuk memulai nota.
                  </td>
                </tr>
              )}

              {keranjang.map((b, i) => (
                <tr key={`${b.produkId}-${b.satuanNama}-${i}`} className="baris-keranjang">
                  <td>
                    <div className="fw-semibold">{b.nama}</div>
                    <div className="small text-secondary">
                      Harga {b.hargaManual ? 'manual' : b.sumberHarga?.toLowerCase()}
                    </div>
                  </td>
                  <td>
                    <select
                      className="form-select form-select-sm"
                      value={b.satuanNama}
                      onChange={(e) => ubahBaris(i, { satuanNama: e.target.value, hargaManual: false })}
                    >
                      {b.daftarSatuan.map((s) => (
                        <option key={s.nama} value={s.nama}>
                          {s.nama}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td>
                    <input
                      type="number"
                      min="0.001"
                      step="1"
                      className="form-control form-control-sm angka"
                      value={b.qty}
                      onChange={(e) => ubahBaris(i, { qty: Number(e.target.value) })}
                    />
                  </td>
                  <td>
                    <input
                      type="number"
                      className="form-control form-control-sm angka"
                      value={b.hargaSatuan}
                      onChange={(e) => ubahBaris(i, { hargaSatuan: Number(e.target.value), hargaManual: true })}
                    />
                  </td>
                  <td className="text-end angka fw-semibold">
                    {rupiah(b.qty * b.hargaSatuan - Number(b.diskonBaris || 0))}
                  </td>
                  <td>
                    <button
                      className="btn btn-sm btn-link text-danger p-0"
                      onClick={() => setKeranjang(keranjang.filter((_, j) => j !== i))}
                      aria-label={`Hapus ${b.nama}`}
                    >
                      <i className="bi bi-x-lg" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="col-12 col-xl-5">
        <div className="kartu p-3">
          <div className="mb-3">
            <label className="form-label small fw-semibold">Pelanggan</label>
            <select
              className="form-select"
              value={pelangganId}
              onChange={(e) => setPelangganId(e.target.value)}
            >
              <option value="">Pembeli umum</option>
              {pelangganList.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.nama} · {p.levelHarga || 'Eceran'}
                </option>
              ))}
            </select>
            {pelangganId && (
              <div className="small text-secondary mt-1">
                Sisa limit{' '}
                <span className="angka">
                  {rupiah(pelangganList.find((p) => p.id === pelangganId)?.sisaLimit)}
                </span>
              </div>
            )}
          </div>

          <div className="mb-3">
            <label className="form-label small fw-semibold">Pembayaran</label>
            <div className="btn-group w-100" role="group">
              {METODE.map((m) => (
                <button
                  key={m}
                  type="button"
                  className={`btn btn-sm ${metode === m ? 'btn-oranye' : 'btn-outline-secondary'}`}
                  onClick={() => setMetode(m)}
                >
                  {m}
                </button>
              ))}
            </div>
          </div>

          <div className="d-flex justify-content-between small mb-1">
            <span className="text-secondary">Subtotal</span>
            <span className="angka">{rupiah(subtotal)}</span>
          </div>

          <div className="d-flex justify-content-between align-items-center mb-2">
            <span className="text-secondary small">Diskon nota</span>
            <input
              type="number"
              className="form-control form-control-sm angka text-end"
              style={{ maxWidth: 140 }}
              value={diskon}
              onChange={(e) => setDiskon(e.target.value)}
              placeholder="0"
            />
          </div>

          <hr />

          <div className="d-flex justify-content-between align-items-baseline mb-3">
            <span className="fw-semibold">Total</span>
            <span className="total-besar angka">{rupiah(total)}</span>
          </div>

          {metode !== 'Tempo' && (
            <>
              <label className="form-label small fw-semibold">Uang diterima</label>
              <input
                type="number"
                className="form-control form-control-lg angka mb-2"
                value={dibayar}
                onChange={(e) => setDibayar(e.target.value)}
                placeholder="0"
              />
              <div className="d-flex justify-content-between mb-3">
                <span className="text-secondary">Kembalian</span>
                <span className="angka fw-semibold">{rupiah(kembalian)}</span>
              </div>
            </>
          )}

          {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
          {pesan && <div className="alert alert-success py-2 small">{pesan}</div>}

          <div className="d-grid gap-2">
            <button className="btn btn-oranye btn-lg" onClick={simpanNota}>
              Simpan nota
            </button>
            <button className="btn btn-outline-secondary" onClick={bersihkan}>
              Batalkan nota
            </button>
          </div>

          {notaTerakhir && (
            <div className="mt-3 p-3 rounded bg-light small">
              <div className="fw-semibold mb-1">Nota terakhir: {notaTerakhir.nomor}</div>
              <div className="d-flex justify-content-between">
                <span>Total</span>
                <span className="angka">{rupiah(notaTerakhir.total)}</span>
              </div>
              <div className="d-flex justify-content-between">
                <span>Kembalian</span>
                <span className="angka">{rupiah(notaTerakhir.kembalian)}</span>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  )
}
