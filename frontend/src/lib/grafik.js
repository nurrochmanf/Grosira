/**
 * Parameter grafik yang dipakai bersama seluruh halaman.
 *
 * Warna deret diambil berurutan dan tidak pernah diputar ulang, sehingga satu
 * hal yang sama (misal metode "Tunai") selalu memakai warna yang sama walaupun
 * saringan tanggal mengubah jumlah deret yang tampil. Urutan ini sudah diuji
 * keterbacaannya untuk buta warna di atas permukaan kartu yang putih.
 */
export const DERET = ['#2a78d6', '#eb6834', '#1baf7a', '#eda100', '#e87ba4', '#008300']

/** Satu warna untuk grafik yang membandingkan besaran, bukan identitas. */
export const BESARAN = '#2a78d6'

/** Warna rangka grafik — selalu lebih redup daripada datanya. */
export const RANGKA = {
  garisBantu: '#e1e0d9',
  sumbu: '#c3c2b7',
  tulisan: '#898781'
}

/** Ketebalan dan bentuk mark, disamakan di semua grafik. */
export const MARK = {
  tebalMaksBatang: 24,
  ujungBatang: [4, 4, 0, 0],
  ujungBatangMendatar: [0, 4, 4, 0],
  tebalGaris: 2,
  jarakAntarBatang: 2
}

/** Sumbu nilai dipersingkat supaya angka rupiah tidak memakan lebar grafik. */
export const singkatRupiah = (n) => {
  const v = Number(n || 0)
  if (Math.abs(v) >= 1_000_000_000) return `${(v / 1_000_000_000).toFixed(1)}M`
  if (Math.abs(v) >= 1_000_000) return `${Math.round(v / 1_000_000)}jt`
  if (Math.abs(v) >= 1_000) return `${Math.round(v / 1_000)}rb`
  return String(v)
}

/** Tanggal ISO menjadi "11 Agu" untuk label sumbu yang sempit. */
export const labelTanggalSingkat = (s) =>
  new Date(s).toLocaleDateString('id-ID', { day: 'numeric', month: 'short' })

/**
 * Rentang tanggal siap pakai untuk nilai awal saringan laporan.
 *
 * Tanggal disusun dari komponen waktu setempat, bukan lewat toISOString yang
 * memakai UTC — di zona WIB, memakai UTC akan memundurkan tanggal satu hari
 * bagi siapa pun yang membuka laporan sebelum pukul tujuh pagi.
 */
export function rentangHariTerakhir(jumlahHari) {
  const setempat = (d) =>
    `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`

  const akhir = new Date()
  const awal = new Date()
  awal.setDate(awal.getDate() - (jumlahHari - 1))
  return { dari: setempat(awal), sampai: setempat(akhir) }
}
