const DASAR = import.meta.env.VITE_API_URL || ''

export function ambilToken() {
  return localStorage.getItem('grosira_token')
}

export function simpanSesi(token, pengguna) {
  localStorage.setItem('grosira_token', token)
  localStorage.setItem('grosira_pengguna', JSON.stringify(pengguna))
}

export function ambilPengguna() {
  const isi = localStorage.getItem('grosira_pengguna')
  return isi ? JSON.parse(isi) : null
}

export function keluar() {
  localStorage.removeItem('grosira_token')
  localStorage.removeItem('grosira_pengguna')
}

export class GagalPermintaan extends Error {
  constructor(pesan, status) {
    super(pesan)
    this.status = status
  }
}

export async function api(jalur, opsi = {}) {
  const token = ambilToken()
  const respon = await fetch(`${DASAR}${jalur}`, {
    ...opsi,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(opsi.headers || {})
    },
    body: opsi.body ? JSON.stringify(opsi.body) : undefined
  })

  if (respon.status === 401) {
    keluar()
    window.location.hash = '#/masuk'
    throw new GagalPermintaan('Sesi berakhir. Masuk kembali untuk melanjutkan.', 401)
  }

  const teks = await respon.text()
  const data = teks ? JSON.parse(teks) : null

  if (!respon.ok) {
    throw new GagalPermintaan(data?.pesan || 'Permintaan gagal diproses.', respon.status)
  }
  return data
}

export const rupiah = (n) =>
  'Rp ' + Number(n || 0).toLocaleString('id-ID', { maximumFractionDigits: 0 })

/**
 * Rupiah yang dipendekkan untuk kartu angka besar, misal "Rp 34,2 jt".
 * Nilai utuhnya tetap ditampilkan lewat atribut title supaya ketelitian
 * tidak hilang bagi yang membutuhkannya.
 */
export const rupiahRingkas = (n) => {
  const v = Number(n || 0)
  const fmt = (x, d) => x.toLocaleString('id-ID', { maximumFractionDigits: d })
  if (Math.abs(v) >= 1_000_000_000) return `Rp ${fmt(v / 1_000_000_000, 1)} M`
  if (Math.abs(v) >= 1_000_000) return `Rp ${fmt(v / 1_000_000, 1)} jt`
  if (Math.abs(v) >= 1_000) return `Rp ${fmt(v / 1_000, 0)} rb`
  return `Rp ${fmt(v, 0)}`
}

export const angka = (n, desimal = 0) =>
  Number(n || 0).toLocaleString('id-ID', { maximumFractionDigits: desimal })

/**
 * Memecah kuantitas satuan dasar menjadi satuan terbesar yang muat,
 * misal 7186 pcs -> "11 dus 48 renceng 10 pcs".
 */
export function stokBertingkat(qtyDasar, satuan, satuanDasar) {
  let sisa = Number(qtyDasar || 0)
  if (sisa <= 0) return `0 ${satuanDasar}`

  const urut = (satuan || [])
    .map((s) => ({ nama: s.nama, faktor: Number(s.faktor) }))
    .filter((s) => s.faktor > 0)
    .sort((a, b) => b.faktor - a.faktor)

  const bagian = []
  for (const s of urut) {
    const jumlah = Math.floor(sisa / s.faktor)
    if (jumlah > 0) {
      bagian.push(`${angka(jumlah)} ${s.nama}`)
      sisa -= jumlah * s.faktor
    }
  }
  // Pecahan yang tidak genap satu satuan terkecil tetap ditampilkan apa adanya.
  if (sisa > 0.0001) bagian.push(`${angka(sisa, 2)} ${satuanDasar}`)

  return bagian.length ? bagian.join(' ') : `0 ${satuanDasar}`
}

export const tanggal = (s) =>
  new Date(s).toLocaleDateString('id-ID', { day: '2-digit', month: 'short', year: 'numeric' })

export const waktu = (s) =>
  new Date(s).toLocaleString('id-ID', { day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' })
