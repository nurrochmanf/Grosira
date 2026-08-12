import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  BarChart, Bar, LineChart, Line, XAxis, YAxis, Tooltip, Legend,
  ResponsiveContainer, CartesianGrid
} from 'recharts'
import { api, rupiah, rupiahRingkas, angka, tanggal } from '../lib/api'
import { DERET, BESARAN, RANGKA, MARK, singkatRupiah, labelTanggalSingkat, rentangHariTerakhir } from '../lib/grafik'

export default function Dasbor() {
  const [ringkas, setRingkas] = useState(null)
  const [harian, setHarian] = useState([])
  const [metode, setMetode] = useState([])
  const [kategori, setKategori] = useState([])
  const [jam, setJam] = useState([])
  const [labaProduk, setLabaProduk] = useState([])
  const [menipis, setMenipis] = useState([])
  const [galat, setGalat] = useState(null)

  useEffect(() => {
    const r = rentangHariTerakhir(30)
    const q = `dari=${r.dari}&sampai=${r.sampai}`

    Promise.all([
      api('/api/laporan/dasbor'),
      api(`/api/laporan/harian?${q}`),
      api(`/api/laporan/metode-bayar?${q}`),
      api(`/api/laporan/kategori?${q}`),
      api(`/api/laporan/jam-sibuk?${q}`),
      api(`/api/laporan/laba-produk?${q}&batas=6`),
      api('/api/stok/menipis')
    ])
      .then(([d, h, mb, kt, jm, lp, mn]) => {
        setRingkas(d)
        setHarian([...h].reverse())
        setMetode(mb)
        setKategori(kt.slice(0, 7))
        // Toko tutup dini hari; jam kosong hanya membuat sumbu jadi panjang tanpa isi.
        setJam(jm.filter((x) => x.jam >= 6 && x.jam <= 22))
        setLabaProduk(lp)
        setMenipis(mn)
      })
      .catch((e) => setGalat(e.message))
  }, [])

  if (galat) return <div className="alert alert-danger">{galat}</div>
  if (!ringkas) return <p className="text-secondary">Menyiapkan angka hari ini…</p>

  const totalMetode = metode.reduce((t, m) => t + m.nilai, 0)
  const jamTersibuk = jam.reduce((a, b) => (b.jumlahNota > (a?.jumlahNota ?? -1) ? b : a), null)

  const kartu = [
    {
      label: 'Omzet hari ini', nilai: rupiahRingkas(ringkas.omzetBersihHariIni),
      utuh: rupiah(ringkas.omzetBersihHariIni),
      // Retur hanya disebut saat memang ada, supaya kartu tidak ramai tanpa perlu.
      catatan: ringkas.returHariIni > 0
        ? `setelah retur ${rupiahRingkas(ringkas.returHariIni)}`
        : undefined
    },
    {
      label: 'Laba kotor hari ini', nilai: rupiahRingkas(ringkas.labaBersihHariIni),
      utuh: rupiah(ringkas.labaBersihHariIni)
    },
    { label: 'Nota hari ini', nilai: angka(ringkas.notaHariIni) },
    {
      label: 'Piutang terbuka', nilai: rupiahRingkas(ringkas.piutangTerbuka),
      utuh: rupiah(ringkas.piutangTerbuka),
      catatan: `${rupiahRingkas(ringkas.piutangLewatTempo)} lewat tempo`, ke: '/piutang'
    },
    {
      label: 'Hutang terbuka', nilai: rupiahRingkas(ringkas.hutangTerbuka),
      utuh: rupiah(ringkas.hutangTerbuka),
      catatan: `${rupiahRingkas(ringkas.hutangLewatTempo)} lewat tempo`, ke: '/hutang'
    },
    { label: 'Barang menipis', nilai: angka(ringkas.produkMenipis), ke: '/stok' }
  ]

  const grafikProduk = labaProduk.map((p) => ({
    nama: p.produk.length > 20 ? p.produk.slice(0, 19) + '…' : p.produk,
    omzet: p.omzet
  }))

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 merek mb-0 me-auto">Dasbor</h1>
        <Link className="btn btn-sm btn-outline-secondary" to="/laporan">
          Lihat laporan lengkap
        </Link>
      </div>

      <div className="row g-3 mb-4">
        {kartu.map((k) => {
          const isi = (
            <>
              <div className="label mb-1">{k.label}</div>
              <div className="nilai" title={k.utuh}>{k.nilai}</div>
              {k.catatan && <div className="small text-secondary mt-1">{k.catatan}</div>}
            </>
          )
          return (
            <div className="col-6 col-lg-2" key={k.label}>
              {k.ke ? (
                <Link className="kartu kartu-angka p-3 h-100 d-block text-decoration-none kartu-tautan" to={k.ke}>
                  {isi}
                </Link>
              ) : (
                <div className="kartu kartu-angka p-3 h-100">{isi}</div>
              )}
            </div>
          )
        })}
      </div>

      {/* Tren utama */}
      <div className="row g-3 mb-3">
        <div className="col-12 col-xl-8">
          <div className="kartu p-3 h-100">
            <h2 className="h6 mb-1">Omzet dan laba kotor 30 hari terakhir</h2>
            <p className="small text-secondary mb-3">
              Jarak antara kedua garis adalah harga pokok yang terpakai. Keduanya sudah
              dikurangi retur pada hari retur itu terjadi.
            </p>
            <div style={{ height: 280 }}>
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
                    type="monotone" dataKey="omzetBersih" name="Omzet"
                    stroke={DERET[0]} strokeWidth={MARK.tebalGaris} dot={false}
                    activeDot={{ r: 4, strokeWidth: 2, stroke: '#fff' }}
                  />
                  <Line
                    type="monotone" dataKey="labaBersih" name="Laba kotor"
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
            <h2 className="h6 mb-1">Cara bayar 30 hari terakhir</h2>
            <p className="small text-secondary mb-3">
              Bagian &ldquo;Tempo&rdquo; adalah uang yang belum benar-benar masuk.
            </p>

            {totalMetode === 0 ? (
              <p className="text-secondary small mb-0">Belum ada penjualan pada rentang ini.</p>
            ) : (
              <>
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

      {/* Insight kedua */}
      <div className="row g-3 mb-3">
        <div className="col-12 col-lg-6">
          <div className="kartu p-3 h-100">
            <h2 className="h6 mb-1">Jam paling ramai</h2>
            <p className="small text-secondary mb-3">
              {jamTersibuk
                ? `Paling banyak nota masuk pukul ${String(jamTersibuk.jam).padStart(2, '0')}.00 — dasar untuk mengatur giliran kasir.`
                : 'Belum ada data transaksi.'}
            </p>
            <div style={{ height: 220 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={jam} margin={{ top: 4, right: 8, bottom: 0, left: 8 }}>
                  <CartesianGrid vertical={false} stroke={RANGKA.garisBantu} />
                  <XAxis
                    dataKey="jam"
                    tickFormatter={(j) => `${String(j).padStart(2, '0')}`}
                    tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                    stroke={RANGKA.sumbu}
                  />
                  <YAxis
                    allowDecimals={false}
                    tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                    stroke={RANGKA.sumbu}
                    width={32}
                  />
                  <Tooltip
                    formatter={(v) => [`${v} nota`, 'Jumlah nota']}
                    labelFormatter={(j) => `Pukul ${String(j).padStart(2, '0')}.00`}
                    contentStyle={{ fontSize: 12, borderRadius: 8, borderColor: RANGKA.garisBantu }}
                  />
                  <Bar
                    dataKey="jumlahNota" name="Jumlah nota" fill={BESARAN}
                    radius={MARK.ujungBatang} maxBarSize={MARK.tebalMaksBatang}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>
        </div>

        <div className="col-12 col-lg-6">
          <div className="kartu p-3 h-100">
            <h2 className="h6 mb-1">Omzet per kategori</h2>
            <p className="small text-secondary mb-3">30 hari terakhir</p>
            <div style={{ height: 220 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={kategori}
                  layout="vertical"
                  margin={{ top: 4, right: 16, bottom: 4, left: 8 }}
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
                    dataKey="kategori"
                    width={124}
                    tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                    stroke={RANGKA.sumbu}
                  />
                  <Tooltip
                    formatter={(v) => [rupiah(v), 'Omzet']}
                    contentStyle={{ fontSize: 12, borderRadius: 8, borderColor: RANGKA.garisBantu }}
                  />
                  <Bar
                    dataKey="omzet" name="Omzet" fill={BESARAN}
                    radius={MARK.ujungBatangMendatar} maxBarSize={MARK.tebalMaksBatang}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>
        </div>
      </div>

      {/* Barang & kulakan */}
      <div className="row g-3">
        <div className="col-12 col-lg-7">
          <div className="kartu p-3 h-100">
            <h2 className="h6 mb-1">Barang penyumbang omzet terbesar</h2>
            <p className="small text-secondary mb-3">30 hari terakhir</p>
            <div style={{ height: 240 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={grafikProduk}
                  layout="vertical"
                  margin={{ top: 4, right: 16, bottom: 4, left: 8 }}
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
                    width={150}
                    tick={{ fontSize: 11, fill: RANGKA.tulisan }}
                    stroke={RANGKA.sumbu}
                  />
                  <Tooltip
                    formatter={(v) => [rupiah(v), 'Omzet']}
                    contentStyle={{ fontSize: 12, borderRadius: 8, borderColor: RANGKA.garisBantu }}
                  />
                  <Bar
                    dataKey="omzet" name="Omzet" fill={BESARAN}
                    radius={MARK.ujungBatangMendatar} maxBarSize={MARK.tebalMaksBatang}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>
        </div>

        <div className="col-12 col-lg-5">
          <div className="kartu p-3 h-100">
            <h2 className="h6 mb-3">Perlu segera dikulak</h2>
            {menipis.length === 0 ? (
              <p className="text-secondary small mb-0">Semua barang masih di atas titik pesan ulang.</p>
            ) : (
              <ul className="list-unstyled mb-0">
                {menipis.slice(0, 8).map((m) => (
                  <li key={m.produkId} className="d-flex justify-content-between border-bottom py-2">
                    <div>
                      <div className="small fw-semibold">{m.nama}</div>
                      <div className="small text-secondary">
                        sisa {angka(m.stokDasar, 2)} {m.satuanDasar}
                      </div>
                    </div>
                    <span className="badge text-bg-warning align-self-center angka">
                      beli {angka(m.usulanBeliDasar, 0)}
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>
      </div>
    </>
  )
}
