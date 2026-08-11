import { api } from './api'

const KUNCI = 'grosira_antrean_nota'

/**
 * Nota yang dibuat saat internet putus disimpan di perangkat, lalu dikirim
 * ulang begitu koneksi kembali. Setiap nota membawa idempotencyKey agar
 * pengiriman ganda tidak membuat dua nota di server.
 */
export function bacaAntrean() {
  try {
    return JSON.parse(localStorage.getItem(KUNCI) || '[]')
  } catch {
    return []
  }
}

export function tulisAntrean(daftar) {
  localStorage.setItem(KUNCI, JSON.stringify(daftar))
  window.dispatchEvent(new CustomEvent('grosira:antrean', { detail: daftar.length }))
}

export function tambahKeAntrean(nota) {
  const daftar = bacaAntrean()
  daftar.push(nota)
  tulisAntrean(daftar)
  return daftar.length
}

export function buatKunciNota() {
  const acak = crypto.randomUUID ? crypto.randomUUID() : String(Math.random()).slice(2)
  return `${Date.now()}-${acak}`
}

/** Mengirim seluruh antrean. Nota yang ditolak server tetap dilaporkan ke pengguna. */
export async function kirimAntrean() {
  const daftar = bacaAntrean()
  if (daftar.length === 0) return { terkirim: 0, gagal: [] }

  const hasil = await api('/api/penjualan/sinkron', { method: 'POST', body: daftar })
  const kunciBerhasil = new Set(hasil.berhasil.map((x) => x.idempotencyKey))
  const kunciGagal = new Set(hasil.gagal.map((x) => x.idempotencyKey))

  // Nota gagal disimpan agar pemilik dapat memeriksanya; sisanya dibuang.
  const tersisa = daftar.filter((n) => kunciGagal.has(n.idempotencyKey))
  tulisAntrean(tersisa)

  return { terkirim: kunciBerhasil.size, gagal: hasil.gagal }
}

/** Mendaftarkan pengiriman otomatis saat perangkat kembali daring. */
export function pasangSinkronOtomatis(saatSelesai) {
  const jalankan = async () => {
    if (!navigator.onLine || bacaAntrean().length === 0) return
    try {
      const hasil = await kirimAntrean()
      saatSelesai?.(hasil)
    } catch {
      // Tetap dalam antrean; percobaan berikutnya saat online lagi.
    }
  }
  window.addEventListener('online', jalankan)
  const pewaktu = setInterval(jalankan, 30000)
  return () => {
    window.removeEventListener('online', jalankan)
    clearInterval(pewaktu)
  }
}
