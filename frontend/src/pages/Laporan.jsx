import { useEffect, useMemo, useState } from 'react'
import {
  BarChart, Bar, LineChart, Line, XAxis, YAxis, Tooltip, Legend,
  ResponsiveContainer, CartesianGrid
} from 'recharts'
import { api, rupiah, rupiahRingkas, angka, tanggal, ambilPengguna } from '../lib/api'
import { DERET, BESARAN, RANGKA, MARK, singkatRupiah, labelTanggalSingkat, rentangHariTerakhir } from '../lib/grafik'
import { eksporPdf } from '../lib/pdf'

const TAB = [
  ['ringkasan', 'Ringkasan penjualan'],
  ['produk', 'Laba per barang'],
  ['mati', 'Barang tidak bergerak']
]

const PRASET = [
  ['Hari ini', 1],
  ['7 hari', 7],
  ['30 hari', 30],
  ['90 hari', 90]
]

export default function Laporan() {
  const awal = rentangHariTerakhir(30)
  const [tab, setTab] = useState('ringkasan')
  const [dari, setDari] = useState(awal.dari)
  const [sampai, setSampai] = useState(awal.sampai)
  const [produkId, setProdukId] = useState('')
  const [hariMati, setHariMati] = useState(60)

  const [daftarProduk, setDaftarProduk] = useState([])
  const [harian, setHarian] = useState([])
  const [metode, setMetode] = useState([])
  const [labaProduk, setLabaProduk] = useState([])
  const [mati, setMati] = useState(null)
  const [galat, setGalat] = useState(null)
  const [memuat, setMemuat] = useState(false)

  const pengguna = ambilPengguna()
  const rentang = `${tanggal(dari)} – ${tanggal(sampai)}`

  useEffect(() => {
    api('/api/produk?batas=200').then(setDaftarProduk).catch(() => {})
  }, [])

  useEffect(() => {
    let batal = false
    const q = `dari=${dari}&sampai=${sampai}`
    setMemuat(true)
    setGalat(null)

    const tugas =
      tab === 'ringkasan'
        ? Promise.all([api(`/api/laporan/harian?${q}`), api(`/api/laporan/metode-bayar?${q}`)]).then(
            ([h, m]) => {
              if (batal) return
              setHarian([...h].reverse())
              setMetode(m)
            }
          )
        : tab === 'produk'
        ? api(`/api/laporan/laba-produk?${q}${produkId ? `&produkId=${produkId}` : ''}&batas=200`).then(
            (d) => !batal && setLabaProduk(d)
          )
        : api(`/api/laporan/produk-mati?hari=${hariMati}`).then((d) => !batal && setMati(d))

    tugas.catch((e) => !batal && setGalat(e.message)).finally(() => !batal && setMemuat(false))
    return () => {
      batal = true
    }
  }, [tab, dari, sampai, produkId, hariMati])

  function pakaiPraset(hari) {
    const r = rentangHariTerakhir(hari)
    setDari(r.dari)
    setSampai(r.sampai)
  }

  // ---------- Ringkasan ----------
  const total = useMemo(
    () =>
      harian.reduce(
        (t, h) => ({
          nota: t.nota + h.jumlahNota,
          omzet: t.omzet + h.omzet,
          laba: t.laba + h.labaKotor,
          tunai: t.tunai + h.tunai,
          nonTunai: t.nonTunai + h.nonTunai,
          tempo: t.tempo + h.tempo
        }),
        { nota: 0, omzet: 0, laba: 0, tunai: 0, nonTunai: 0, tempo: 0 }
      ),
    [harian]
  )
  const margin = total.omzet === 0 ? 0 : (total.laba / total.omzet) * 100
  const rataNota = total.nota === 0 ? 0 : total.omzet / total.nota
  const totalMetode = metode.reduce((t, m) => t + m.nilai, 0)

  function cetakRingkasan() {
    eksporPdf({
      judul: 'Ringkasan Penjualan',
      subjudul: `Rekap harian ${rentang}`,
      cabang: pengguna?.cabangNama,
      saringan: [['Rentang', rentang]],
      ringkasan: [
        ['Jumlah nota', angka(total.nota)],
        ['Omzet', rupiah(total.omzet)],
        ['Laba kotor', rupiah(total.laba)],
        ['Margin', `${angka(margin, 1)}%`],
        ['Rata-rata per nota', rupiah(rataNota)]
      ],
      kolom: ['Tanggal', 'Nota', 'Omzet', 'Laba kotor', 'Tunai', 'QRIS/Transfer', 'Tempo'],
      baris: [...harian]
        .reverse()
        .map((h) => [
          tanggal(h.tanggal), angka(h.jumlahNota), rupiah(h.omzet), rupiah(h.labaKotor),
          rupiah(h.tunai), rupiah(h.nonTunai), rupiah(h.tempo)
        ]),
      perataanKanan: [1, 2, 3, 4, 5, 6],
      namaBerkas: `ringkasan-penjualan-${dari}-sd-${sampai}.pdf`
    })
  }

  function cetakLabaProduk() {
    const namaProduk = daftarProduk.find((p) => p.id === produkId)?.nama
    eksporPdf({
      judul: 'Laba per Barang',
      subjudul: `Laba kotor per barang ${rentang}`,
      cabang: pengguna?.cabangNama,
      saringan: [['Rentang', rentang], ['Barang', namaProduk || 'Semua barang']],
      ringkasan: [
        ['Jenis barang', angka(labaProduk.length)],
        ['Omzet', rupiah(labaProduk.reduce((t, p) => t + p.omzet, 0))],
        ['Laba kotor', rupiah(labaProduk.reduce((t, p) => t + p.labaKotor, 0))]
      ],
      kolom: ['Barang', 'Terjual', 'Omzet', 'Harga pokok', 'Laba kotor', 'Margin'],
      baris: labaProduk.map((p) => [
        p.produk, `${angka(p.qtyTerjual, 2)} ${p.satuanDasar}`, rupiah(p.omzet),
        rupiah(p.hpp), rupiah(p.labaKotor), `${angka(p.marginPersen, 1)}%`
      ]),
      perataanKanan: [1, 2, 3, 4, 5],
      namaBerkas: `laba-barang-${dari}-sd-${sampai}.pdf`
    })
  }

  function cetakMati() {
    eksporPdf({
      judul: 'Barang Tidak Bergerak',
      subjudul: `Tidak terjual sama sekali dalam ${hariMati} hari terakhir`,
      cabang: pengguna?.cabangNama,
      saringan: [['Periode diam', `${hariMati} hari`]],
      ringkasan: [
        ['Jumlah barang', angka(mati?.data.length || 0)],
        ['Modal tertahan', rupiah((mati?.data || []).reduce((t, m) => t + m.nilaiTertahan, 0))]
      ],
      kolom: ['Kode', 'Barang', 'Sisa stok', 'Modal tertahan'],
      baris: (mati?.data || []).map((m) => [
        m.kode, m.nama, `${angka(m.qtyDasar, 2)} ${m.satuanDasar}`, rupiah(m.nilaiTertahan)
      ]),
      perataanKanan: [2, 3],
      namaBerkas: `barang-tidak-bergerak-${hariMati}hari.pdf`
    })
  }

  const grafikProduk = labaProduk.slice(0, 10).map((p) => ({
    nama: p.produk.length > 22 ? p.produk.slice(0, 21) + '…' : p.produk,
    labaKotor: p.labaKotor
  }))

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 merek mb-0 me-auto">Laporan</h1>
        <button
          className="btn btn-outline-danger"
          onClick={tab === 'ringkasan' ? cetakRingkasan : tab === 'produk' ? cetakLabaProduk : cetakMati}
        >
          <i className="bi bi-filetype-pdf me-1" />
          Ekspor PDF
        </button>
      </div>

      <ul className="nav nav-pills mb-3 gap-1">
        {TAB.map(([nilai, label]) => (
          <li className="nav-item" key={nilai}>
            <button className={`nav-link ${tab === nilai ? 'active' : ''}`} onClick={() => setTab(nilai)}>
              {label}
            </button>
          </li>
        ))}
      </ul>

      {/* Saringan berada dalam satu baris di atas seluruh isi laporan. */}
      <div className="kartu p-3 mb-3">
        {tab === 'mati' ? (
          <div className="row g-2 align-items-end">
            <div className="col-auto">
              <label className="form-label small fw-semibold">Tidak terjual selama</label>
              <select
                className="form-select"
                value={hariMati}
                onChange={(e) => setHariMati(Number(e.target.value))}
              >
                {[30, 60, 90, 180].map((h) => (
                  <option key={h} value={h}>
                    {h} hari terakhir
                  </option>
                ))}
              </select>
            </div>
          </div>
        ) : (
          <div className="row g-2 align-items-end">
            <div className="col-auto">
              <label className="form-label small fw-semibold">Dari tanggal</label>
              <input type="date" className="form-control" value={dari} onChange={(e) => setDari(e.target.value)} />
            </div>
            <div className="col-auto">
              <label className="form-label small fw-semibold">Sampai tanggal</label>
              <input
                type="date"
                className="form-control"
                value={sampai}
                onChange={(e) => setSampai(e.target.value)}
              />
            </div>
            <div className="col-auto">
              <div className="btn-group" role="group">
                {PRASET.map(([label, hari]) => (
                  <button
                    key={label}
                    type="button"
                    className="btn btn-sm btn-outline-secondary"
                    onClick={() => pakaiPraset(hari)}
                  >
                    {label}
                  </button>
                ))}
              </div>
            </div>
            {tab === 'produk' && (
              <div className="col-12 col-md-4">
                <label className="form-label small fw-semibold">Barang</label>
                <select className="form-select" value={produkId} onChange={(e) => setProdukId(e.target.value)}>
                  <option value="">Semua barang</option>
                  {daftarProduk.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.nama}
                    </option>
                  ))}
                </select>
              </div>
            )}
          </div>
        )}
      </div>

      {galat && <div className="alert alert-danger py-2 small">{galat}</div>}
      {memuat && <div className="text-secondary small mb-2">Menyiapkan laporan…</div>}

      {/* ---------------- Ringkasan ---------------- */}
      {tab === 'ringkasan' && (
        <>
          <div className="row g-3 mb-3">
            {[
              ['Jumlah nota', angka(total.nota), null],
              ['Omzet', rupiahRingkas(total.omzet), rupiah(total.omzet)],
              ['Laba kotor', rupiahRingkas(total.laba), rupiah(total.laba)],
              ['Margin', `${angka(margin, 1)}%`, null],
              ['Rata-rata per nota', rupiahRingkas(rataNota), rupiah(rataNota)]
            ].map(([label, nilai, utuh]) => (
              <div className="col-6 col-lg" key={label}>
                <div className="kartu kartu-angka p-3 h-100">
                  <div className="label mb-1">{label}</div>
                  <div className="nilai" title={utuh || undefined}>{nilai}</div>
                </div>
              </div>
            ))}
          </div>

          <div className="row g-3 mb-3">
            <div className="col-12 col-xl-8">
              <div className="kartu p-3 h-100">
                <h2 className="h6 mb-1">Omzet dan laba kotor per hari</h2>
                <p className="small text-secondary mb-3">{rentang}</p>
                <div style={{ height: 300 }}>
                  <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={harian} margin={{ top: 8, right: 16, bottom: 0, left: 8 }}>
                      <CartesianGrid vertical={false} stroke={RANGKA.garisBantu} />
                      <XAxis
                        dataKey="tanggal"
                        tickFormatter={labelTanggalSingkat}
                        tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                        stroke={RANGKA.sumbu}
                        minTickGap={24}
                      />
                      <YAxis
                        tickFormatter={singkatRupiah}
                        tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                        stroke={RANGKA.sumbu}
                        width={54}
                      />
                      <Tooltip
                        formatter={(v, n) => [rupiah(v), n]}
                        labelFormatter={(l) => tanggal(l)}
                        contentStyle={{ fontSize: 12, borderRadius: 8, borderColor: RANGKA.garisBantu }}
                      />
                      <Legend wrapperStyle={{ fontSize: 12 }} />
                      <Line
                        type="monotone" dataKey="omzet" name="Omzet"
                        stroke={DERET[0]} strokeWidth={MARK.tebalGaris} dot={false}
                        activeDot={{ r: 4, strokeWidth: 2, stroke: '#fff' }}
                      />
                      <Line
                        type="monotone" dataKey="labaKotor" name="Laba kotor"
                        stroke={DERET[1]} strokeWidth={MARK.tebalGaris} dot={false}
                        activeDot={{ r: 4, strokeWidth: 2, stroke: '#fff' }}
                      />
                    </LineChart>
                  </ResponsiveContainer>
                </div>
              </div>
            </div>

            <div className="col-12 col-xl-4">
              <div className="kartu p-3 h-100">
                <h2 className="h6 mb-1">Komposisi cara bayar</h2>
                <p className="small text-secondary mb-3">
                  Bagian &ldquo;Tempo&rdquo; adalah uang yang belum benar-benar masuk.
                </p>

                {totalMetode === 0 ? (
                  <p className="text-secondary small mb-0">Belum ada penjualan pada rentang ini.</p>
                ) : (
                  <>
                    {/* Satu batang bertumpuk: bagian terhadap keseluruhan. */}
                    <div className="d-flex mb-3" style={{ height: 28 }}>
                      {metode.map((m, i) => (
                        <div
                          key={m.metode}
                          title={`${m.metode}: ${rupiah(m.nilai)}`}
                          style={{
                            width: `${(m.nilai / totalMetode) * 100}%`,
                            background: DERET[i],
                            marginRight: i < metode.length - 1 ? MARK.jarakAntarBatang : 0,
                            borderRadius: i === 0 ? '4px 0 0 4px' : i === metode.length - 1 ? '0 4px 4px 0' : 0
                          }}
                        />
                      ))}
                    </div>

                    <ul className="list-unstyled mb-0">
                      {metode.map((m, i) => (
                        <li key={m.metode} className="d-flex align-items-center gap-2 py-1">
                          <span
                            className="rounded-circle flex-shrink-0"
                            style={{ width: 10, height: 10, background: DERET[i] }}
                          />
                          <span className="small">{m.metode}</span>
                          <span className="small text-secondary">{m.jumlahNota} nota</span>
                          <span className="small angka ms-auto fw-semibold">{rupiah(m.nilai)}</span>
                          <span className="small text-secondary angka" style={{ width: 44, textAlign: 'right' }}>
                            {angka((m.nilai / totalMetode) * 100, 1)}%
                          </span>
                        </li>
                      ))}
                    </ul>
                  </>
                )}
              </div>
            </div>
          </div>

          <div className="kartu table-responsive">
            <table className="table tabel-rapi mb-0">
              <thead>
                <tr>
                  <th>Tanggal</th>
                  <th className="text-end">Nota</th>
                  <th className="text-end">Omzet</th>
                  <th className="text-end">Laba kotor</th>
                  <th className="text-end">Tunai</th>
                  <th className="text-end">QRIS/Transfer</th>
                  <th className="text-end">Tempo</th>
                </tr>
              </thead>
              <tbody>
                {harian.length === 0 && (
                  <tr>
                    <td colSpan={7} className="text-center text-secondary py-4">
                      Belum ada penjualan pada rentang ini.
                    </td>
                  </tr>
                )}
                {[...harian].reverse().map((h) => (
                  <tr key={h.tanggal}>
                    <td>{tanggal(h.tanggal)}</td>
                    <td className="text-end angka">{angka(h.jumlahNota)}</td>
                    <td className="text-end angka fw-semibold">{rupiah(h.omzet)}</td>
                    <td className="text-end angka text-success">{rupiah(h.labaKotor)}</td>
                    <td className="text-end angka">{rupiah(h.tunai)}</td>
                    <td className="text-end angka">{rupiah(h.nonTunai)}</td>
                    <td className="text-end angka">{rupiah(h.tempo)}</td>
                  </tr>
                ))}
              </tbody>
              {harian.length > 0 && (
                <tfoot>
                  <tr className="fw-semibold">
                    <td>Total</td>
                    <td className="text-end angka">{angka(total.nota)}</td>
                    <td className="text-end angka">{rupiah(total.omzet)}</td>
                    <td className="text-end angka">{rupiah(total.laba)}</td>
                    <td className="text-end angka">{rupiah(total.tunai)}</td>
                    <td className="text-end angka">{rupiah(total.nonTunai)}</td>
                    <td className="text-end angka">{rupiah(total.tempo)}</td>
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
        </>
      )}

      {/* ---------------- Laba per barang ---------------- */}
      {tab === 'produk' && (
        <>
          {grafikProduk.length > 0 && (
            <div className="kartu p-3 mb-3">
              <h2 className="h6 mb-1">Sepuluh barang penyumbang laba terbesar</h2>
              <p className="small text-secondary mb-3">{rentang}</p>
              <div style={{ height: Math.max(220, grafikProduk.length * 34) }}>
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart
                    data={grafikProduk}
                    layout="vertical"
                    margin={{ top: 4, right: 24, bottom: 4, left: 8 }}
                    barCategoryGap={MARK.jarakAntarBatang}
                  >
                    <CartesianGrid horizontal={false} stroke={RANGKA.garisBantu} />
                    <XAxis
                      type="number"
                      tickFormatter={singkatRupiah}
                      tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                      stroke={RANGKA.sumbu}
                    />
                    <YAxis
                      type="category"
                      dataKey="nama"
                      width={160}
                      tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                      stroke={RANGKA.sumbu}
                    />
                    <Tooltip
                      formatter={(v) => rupiah(v)}
                      contentStyle={{ fontSize: 12, borderRadius: 8, borderColor: RANGKA.garisBantu }}
                    />
                    <Bar
                      dataKey="labaKotor" name="Laba kotor" fill={BESARAN}
                      radius={MARK.ujungBatangMendatar} maxBarSize={MARK.tebalMaksBatang}
                    />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </div>
          )}

          <div className="kartu table-responsive">
            <table className="table tabel-rapi mb-0">
              <thead>
                <tr>
                  <th>Barang</th>
                  <th className="text-end">Terjual</th>
                  <th className="text-end">Omzet</th>
                  <th className="text-end">Harga pokok</th>
                  <th className="text-end">Laba kotor</th>
                  <th className="text-end">Margin</th>
                </tr>
              </thead>
              <tbody>
                {labaProduk.length === 0 && (
                  <tr>
                    <td colSpan={6} className="text-center text-secondary py-4">
                      Belum ada penjualan pada saringan ini.
                    </td>
                  </tr>
                )}
                {labaProduk.map((p) => (
                  <tr key={p.produk}>
                    <td className="fw-semibold">{p.produk}</td>
                    <td className="text-end angka">
                      {angka(p.qtyTerjual, 2)} {p.satuanDasar}
                    </td>
                    <td className="text-end angka">{rupiah(p.omzet)}</td>
                    <td className="text-end angka text-secondary">{rupiah(p.hpp)}</td>
                    <td className="text-end angka fw-semibold text-success">{rupiah(p.labaKotor)}</td>
                    <td className="text-end angka">{angka(p.marginPersen, 1)}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {/* ---------------- Barang tidak bergerak ---------------- */}
      {tab === 'mati' && mati && (
        <div className="kartu table-responsive">
          <p className="small text-secondary p-3 mb-0">
            Barang yang tidak terjual sama sekali dalam {mati.hari} hari terakhir, diurutkan dari modal
            terbesar yang mengendap.
          </p>
          <table className="table tabel-rapi mb-0">
            <thead>
              <tr>
                <th>Barang</th>
                <th className="text-end">Sisa stok</th>
                <th className="text-end">Modal tertahan</th>
              </tr>
            </thead>
            <tbody>
              {mati.data.length === 0 && (
                <tr>
                  <td colSpan={3} className="text-center text-secondary py-4">
                    Semua barang bergerak dalam periode ini.
                  </td>
                </tr>
              )}
              {mati.data.map((m) => (
                <tr key={m.kode}>
                  <td>
                    <div className="fw-semibold">{m.nama}</div>
                    <div className="small text-secondary">{m.kode}</div>
                  </td>
                  <td className="text-end angka">
                    {angka(m.qtyDasar, 2)} {m.satuanDasar}
                  </td>
                  <td className="text-end angka">{rupiah(m.nilaiTertahan)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
