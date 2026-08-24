# GROSIRA — Tinjauan Pekerjaan & Rekomendasi Lanjutan

Ditulis 21 Agustus 2026, diperbarui setelah rekomendasi 1 dan 2 dikerjakan. Dokumen ini
merangkum apa yang sudah dikerjakan, apa yang sudah bisa dipakai hari ini, dan apa yang
sebaiknya dikerjakan berikutnya beserta alasannya.

Untuk alasan rancangan yang lebih rinci per keputusan, lihat bagian **"Keputusan
rancangan yang perlu diketahui"** di [README.md](README.md). Dokumen ini melihat dari
ketinggian yang berbeda: bukan *mengapa satu hal dibuat begitu*, melainkan *sudah
sampai mana dan ke mana berikutnya*.

---

## 1. Keadaan sekarang dalam angka

| Ukuran | Jumlah |
| ------ | ------ |
| Tabel basis data | 33 |
| View laporan | 5 |
| Endpoint REST | 83 |
| Layanan (business logic) | 8 |
| Halaman frontend | 20 |
| Baris kode C# | ~5.500 |
| Baris kode JSX/JS | ~7.200 |
| Berkas migrasi SQL (sejarah) | 9 |
| Migrasi EF Core | 1 (skema penuh) |
| Uji otomatis | **54**, semuanya hijau |

Aplikasi berjalan penuh: PostgreSQL + .NET 8 Web API + React (Vite) & Bootstrap 5,
dengan data demo 63 barang, 56 pelanggan, 55 pemasok, dan 250 nota.

---

## 2. Apa yang sudah dikerjakan

Pekerjaan berjalan dalam empat gelombang. Tiga sudah masuk riwayat git, satu masih di
ruang kerja.

### Gelombang 1 — Tulang punggung (`508e83c`, `c832d7e`)

Kasir, master barang dengan satuan bertingkat, harga bertingkat, kartu stok dengan
harga pokok rata-rata bergerak, piutang, hutang, opname, laporan laba, cetak struk,
dan penanganan offline. Kredensial dipisahkan dari berkas yang masuk repositori.

### Gelombang 2 — Pertanggungjawaban uang (`af78d97`)

Empat modul yang saling terkait, supaya uang di laci bisa dipertanggungjawabkan sampai
akhir hari:

- **Shift kasir** — buka/tutup shift, kas seharusnya dihitung dari uang yang benar-benar
  lewat laci, angka penutupan disimpan sebagai cuplikan tetap.
- **Retur dua arah** — retur penjualan dan pembelian sebagai dokumen tersendiri yang
  tidak pernah mengubah nota aslinya.
- **Mutasi kas di luar penjualan** — kategori dan keterangan wajib, supaya pengeluaran
  kecil tidak muncul sebagai selisih kurang saat tutup shift.
- **Pembatalan nota & kelola pengguna** — pembatalan dipisah tegas dari retur; pengguna
  dinonaktifkan, tidak pernah dihapus.

### Gelombang 3 — Prioritas 1 (belum di-commit)

Empat modul yang tanpanya aplikasi belum layak dipakai toko sungguhan:

**a. Kelola daftar harga dari aplikasi.** Sebelumnya `aturan_harga` hanya bisa diisi
lewat SQL — celah terlebar antara janji aplikasi ("harga dipilih sistem") dan
kenyataannya. Sekarang ada halaman Harga dengan CRUD aturan, kelola level harga, dan
panel pratinjau.

**b. Harga dibedakan per satuan.** Kolom baru `aturan_harga.satuan_id`. "Beli banyak"
dan "beli per dus" bukan hal yang sama di toko grosir, dan sebelumnya perbedaan itu
hanya bisa didekati lewat ambang kuantitas. Terbukti pada data nyata:

```
48 botol  ->  Rp   3.000/botol   total Rp 144.000   (Dasar)
1 dus     ->  Rp 132.000/dus     total Rp 132.000   (Umum per satuan)
```

Jumlah barangnya identik; yang membedakan hanya satuannya.

**c. Penerimaan barang bertahap.** Satu pesanan boleh datang berkali-kali, tiap
kedatangan menjadi dokumen `penerimaan` dengan hutangnya sendiri dan tempo dihitung dari
tanggal barang itu tiba. Pesanan juga bisa diubah dan dibatalkan selama barangnya belum
datang.

**d. Surat jalan.** Dokumen `pengiriman` dengan status satu arah Disiapkan → Dikirim →
Diterima, nama penerima wajib, dan halaman cetak A5.

Semuanya sudah diuji langsung terhadap basis data pengembangan, bukan hanya
dikompilasi — termasuk jalur penolakannya (harga di bawah minimum, kelebihan kiriman,
lompat status, batalkan yang sudah diterima).

### Gelombang 4 — Fondasi: uji otomatis & migrasi EF Core (belum di-commit)

Dua pekerjaan yang tidak menambah satu pun fitur terlihat, tetapi menentukan berapa
mahal seluruh pekerjaan sesudahnya.

**a. Skema pindah ke migrasi EF Core.** `GrosiraDbContext` ditulis ulang menjadi
pemetaan lengkap — panjang teks, ketelitian angka, nilai bawaan, indeks, nama batasan,
dan 72 kunci asing — supaya model benar-benar menggambarkan basis data. Dari model itu
dibangkitkan satu migrasi `Awal` yang membangun seluruh skema dari nol; bagian yang
tidak bisa dinyatakan model (indeks ekspresi, view laporan, tabel dan fungsi penomoran)
ditulis sebagai SQL mentah di dalam migrasi yang sama.

Kesetaraannya dibuktikan, bukan diperkirakan: basis data yang dibangun dari nol lewat
migrasi dibandingkan katalognya dengan basis data yang sudah berjalan — **492 baris
struktur dan 106 kunci asing/utama, tanpa selisih.** Satu-satunya beda semula adalah 37
indeks kunci asing yang dibuat EF tetapi tidak ada di skema tulisan tangan; berkas
`db/009_pindah_ke_migrasi_ef.sql` menambahkannya ke basis data lama sekaligus menandai
migrasi awal sebagai sudah dijalankan.

**b. 54 uji integrasi** atas empat layanan yang memegang uang, memakai PostgreSQL
sungguhan. Tiap kali uji dijalankan, sebuah basis data bernama acak dibuat, **skemanya
dibangun lewat migrasi**, lalu dihapus — sehingga migrasinya ikut terbukti setiap kali.

| Berkas uji | Jumlah | Cakupan |
| ---------- | ------ | ------- |
| `UjiLayananHarga` | 16 | enam jenjang aturan, ambang kuantitas, harga minimum, masa berlaku, pembulatan harga per satuan |
| `UjiLayananPenjualan` | 16 | stok & kartu stok, idempotensi, piutang, limit kredit, sifat semua-atau-tidak, pembatalan |
| `UjiLayananRetur` | 9 | harga pokok tidak bergeser, potong piutang, retur bertahap, potong beberapa hutang |
| `UjiLayananPembelian` | 13 | penerimaan bertahap, hutang per kedatangan, ubah & batal, penjaga nilai bawaan EF |

---

## 3. Fitur yang tersedia hari ini

### Penjualan

| Fitur | Keterangan |
| ----- | ---------- |
| Kasir | Pencarian barang, pindai barcode, satuan bertingkat, harga otomatis |
| Harga otomatis | 6 jenjang: pelanggan × satuan → level × satuan → umum × satuan |
| Harga manual | Diizinkan, tetapi tidak pernah di bawah harga minimum |
| Metode bayar | Tunai, QRIS, Transfer, Tempo |
| Offline | Nota tersimpan di perangkat, disinkron dengan `idempotencyKey` |
| Cetak struk | 80 mm lewat dialog print browser |
| Pembatalan nota | Pemilik/Admin, alasan wajib, dipisah tegas dari retur |
| Riwayat nota | Saring tanggal, cetak ulang |

### Pembelian & persediaan

| Fitur | Keterangan |
| ----- | ---------- |
| Pesanan pembelian | Buat, **ubah**, **batalkan** (selama barang belum datang) |
| Penerimaan barang | **Boleh bertahap**, tiap kedatangan melahirkan hutang sendiri |
| Kartu stok | Setiap pergerakan tercatat dengan saldo berjalan |
| Harga pokok | Rata-rata bergerak, diperbarui saat penerimaan |
| Opname digital | Hitung fisik, sistem menghitung selisih dan nilainya |
| Stok menipis | Daftar barang di bawah titik pesan ulang |
| Retur pembelian | Dibatasi sebesar yang sudah benar-benar tiba |

### Pengiriman

| Fitur | Keterangan |
| ----- | ---------- |
| Daftar perlu diantar | Nota pelanggan yang barangnya belum lengkap surat jalannya |
| Surat jalan | Boleh sebagian, boleh bertahap, alamat disalin ke dokumen |
| Status | Disiapkan → Dikirim → Diterima, satu arah, nama penerima wajib |
| Pembatalan | Kuantitasnya kembali tersedia untuk surat jalan lain |
| Cetak | A5 dengan kolom tanda tangan, harga sengaja tidak dicetak |

### Uang

| Fitur | Keterangan |
| ----- | ---------- |
| Piutang | Umur tagihan, pembayaran, pesan pengingat WhatsApp (teks + tautan) |
| Hutang | Umur tagihan per ember, pembayaran |
| Shift kasir | Modal awal, kas seharusnya, kas fisik, selisih, cuplikan tetap |
| Mutasi kas | Uang keluar/masuk di luar penjualan, kategori & keterangan wajib |

### Laporan

Dasbor hari ini, rekap harian (kotor dan bersih dipisah), laba per produk, produk mati,
komposisi cara bayar, omzet per kategori, jam sibuk, pelanggan teratas. Semuanya bisa
disaring tanggal; sebagian bisa disaring per kasir. Ekspor PDF dari data yang sama
dengan yang tampil di layar.

### Master & pengaturan

Barang (dengan satuan & konversi), kategori, **daftar harga & level harga**, pelanggan,
pemasok, gudang, cabang, pengguna.

### Keamanan & peran

JWT. Empat peran: Pemilik, Admin, Gudang, Kasir. Perubahan harga dan laporan laba
dibatasi Pemilik/Admin; master barang dan penerimaan terbuka untuk Gudang.

---

## 4. Yang masih menjadi celah

Diurutkan menurut seberapa cepat terasa saat aplikasi dipakai sungguhan.

**Promo harga berjangka masih ditolak basis data.** Kolom `berlaku_mulai` dan
`berlaku_sampai` sudah ada dan disaring dengan benar oleh `LayananHarga`, tetapi indeks
unik `ux_aturan_harga_sasaran` tidak menyertakan masa berlaku. Akibatnya harga promo
untuk sasaran yang sama dengan harga yang sedang berlaku — kasus paling lazim, "minggu
ini saja harganya sekian" — ditolak sebagai duplikat. Ditemukan oleh uji otomatis, dan
keadaannya sekarang ditegaskan uji `BATASAN_promo_berjangka_pada_sasaran_yang_sama_masih_ditolak`.

**Uji belum menyentuh lapisan HTTP.** 54 uji menutup empat layanan yang memegang uang,
tetapi controller, penjagaan peran, dan sinkronisasi nota offline belum diuji sama
sekali. Belum ada CI yang menjalankannya otomatis.

**Tidak ada jejak audit.** Perubahan harga, penyesuaian opname, dan pembatalan nota
sudah menyimpan siapa pelakunya di sebagian tempat, tetapi tidak ada satu tempat yang
bisa ditanya "siapa mengubah harga barang ini bulan lalu".

**Halaman Harga tidak nyaman pada skala nyata.** Pemilihan barang memakai `<select>`
berisi ratusan barang, dan tiap aturan diketik satu per satu lewat modal. Untuk 63 barang
demo ini memadai; untuk 2.000 barang sungguhan, tidak.

**Identitas toko belum ada.** Struk dan surat jalan hanya mencetak nama cabang. Belum ada
tabel pengaturan untuk nama toko, alamat, telepon, dan catatan kaki.

**Penerimaan belum bisa dikoreksi.** Salah ketik jumlah saat menerima hanya bisa
diperbaiki lewat retur pembelian, yang secara arti berbeda — retur berarti barang
dikembalikan ke pemasok, bukan angkanya salah.

**Riwayat penerimaan belum punya halaman sendiri.** Endpoint `/api/pembelian/penerimaan`
sudah ada tetapi hanya terpakai lewat modal detail pesanan.

---

## 5. Rekomendasi berikutnya

### ~~Prioritas 1~~ — sudah dikerjakan

**~~1. Uji otomatis untuk layanan yang memegang uang.~~** Selesai: 54 uji integrasi atas
`LayananHarga`, `LayananPenjualan`, `LayananRetur`, dan `LayananPembelian`.

**~~2. Pindahkan skema ke migrasi EF Core.~~** Selesai, dengan kesetaraan skema lama dan
baru yang dibuktikan lewat perbandingan katalog.

### Prioritas 1 baru — kerjakan berikutnya

**1. Perbaiki promo harga berjangka.** Sertakan `berlaku_mulai`/`berlaku_sampai` dalam
indeks unik `ux_aturan_harga_sasaran`, dan buat `LayananHarga` memilih secara pasti
ketika dua aturan berlaku bersamaan — misalnya aturan yang punya tanggal akhir
mengalahkan yang tanpa batas waktu, sehingga promo menang atas harga berjalan. Ini
sekaligus menjadi migrasi EF Core kedua, yang membuktikan alur kerja barunya berjalan.
*Perkiraan: setengah hari. Tanpa ini, dua kolom yang sudah ada di skema dan sudah ada di
antarmuka tidak bisa dipakai untuk keperluannya yang paling lazim.*

**2. CI yang menjalankan `dotnet test` pada setiap dorongan.** Uji yang tidak dijalankan
otomatis pelan-pelan berhenti dijalankan sama sekali. Perlu satu layanan PostgreSQL di
alur kerjanya.
*Perkiraan: setengah hari.*

### Prioritas 2 — terasa dalam pemakaian harian

**3. Ubah harga secara massal.**
Impor/ekspor CSV daftar harga, atau setidaknya "naikkan harga kategori X sebesar 5%".
Pemasok menaikkan harga serempak, dan mengetik ulang ratusan aturan satu per satu bukan
pekerjaan yang akan benar-benar dilakukan orang — akibatnya daftar harga menjadi usang
dan kasir kembali menawar dari ingatan, persis masalah yang aplikasi ini dibuat untuk
menghilangkan.
*Perkiraan: 2 hari.*

**4. Pencarian barang di halaman Harga.**
Ganti `<select>` dengan pencarian seperti di Kasir. Kecil, tetapi menentukan apakah
halaman itu benar-benar dipakai.
*Perkiraan: setengah hari.*

**5. Jejak audit untuk perubahan yang menyangkut uang.**
Satu tabel `audit_log` berisi siapa, kapan, apa yang berubah, dari nilai berapa ke
berapa — untuk harga, harga pokok, opname, pembatalan, dan penerimaan. Modul-modul
penjagaan yang sudah dibangun (pembatalan terbatas peran, pengguna tidak bisa dihapus)
kehilangan separuh gunanya tanpa catatan yang bisa dibaca kembali.
*Perkiraan: 2 hari.*

**6. Identitas toko.**
Tabel `pengaturan` berisi nama toko, alamat, telepon, catatan kaki struk, dan logo.
Dipakai struk dan surat jalan. Diperlukan sebelum dokumen apa pun keluar dari toko ke
tangan pelanggan.
*Perkiraan: 1 hari.*

**7. Koreksi penerimaan.**
Pembatalan satu dokumen penerimaan yang membalik stok, harga pokok, dan hutangnya —
berbeda dari retur pembelian, sama seperti pembatalan nota berbeda dari retur penjualan.
Pola dan alasannya sudah ada di kode, tinggal diterapkan pada sisi pembelian.
*Perkiraan: 1–2 hari.*

### Prioritas 3 — melengkapi janji pitch deck

**8. Pesanan pelanggan (SO) dengan uang muka.** "Besok saya ambil 30 sak, ini DP dulu"
belum bisa dicatat di mana pun. Sekarang lebih mudah dikerjakan karena pola dokumen
bertahap (pesan → penuhi sebagian → sisa) sudah terbukti di modul pembelian dan
pengiriman.

**9. Buat pesanan pembelian dari daftar barang menipis.** `/api/stok/menipis` sudah
menunjukkan apa yang perlu dipesan, tetapi ujungnya buntu.

**10. Riwayat harga beli per pemasok,** untuk menawar dengan angka pembelian terakhir.
Datanya sudah lengkap di `penerimaan_baris`, tinggal disajikan.

**11. Kartu piutang per pelanggan** — rekening koran berisi nota, retur, dan pembayaran
berurutan dengan saldo berjalan, yang dicetak saat penagihan.

**12. Transfer stok antar gudang.** `gudang` masih murni master data; stok dihitung per
cabang.

**13. Pembayaran campuran, PPN, promo otomatis, dan aturan pembulatan kembalian.**
Empat hal yang disebut pitch deck dan belum tersentuh.

**14. Batch dan kedaluwarsa.** Kolomnya sudah ada dan sudah terisi saat penerimaan,
tetapi belum ada pelacakan sisa per batch maupun peringatan mendekati kedaluwarsa.

**15. Pembatasan laju pada endpoint masuk,** masa berlaku token, dan paksa ganti sandi
untuk akun demo yang sandinya tertulis di README.

---

## 6. Catatan keadaan repositori

- **24 berkas belum di-commit** — seluruh gelombang 3. Perlu ditinjau lalu disimpan ke
  riwayat.
- **Basis data pengembangan sudah dijalankan `db/008`,** termasuk pengisian mundur kolom
  `qty_diterima` untuk 163 baris pesanan lama.
- **Ada data uji yang tertinggal** di basis data pengembangan: dua aturan harga air
  mineral (justru berguna untuk mencoba fiturnya), beberapa pesanan `PB/202608/00008`
  sampai `00012`, dan satu surat jalan.
- **Uji sudah ada, CI belum.** `dotnet test` dari akar repositori menjalankan 54 uji;
  belum ada yang menjalankannya otomatis.
- **Basis data uji dibersihkan sendiri.** Tiap kali `dotnet test` dijalankan, satu basis
  data bernama acak dibuat lalu dihapus; tidak ada sisa di server PostgreSQL lokal.

---

## 7. Urutan yang disarankan

```
selesai    uji otomatis + migrasi EF Core
berikutnya promo berjangka (1) + CI (2)
lalu       ubah harga massal (3) + pencarian barang (4) + identitas toko (6)
           jejak audit (5) + koreksi penerimaan (7)
           pesanan pelanggan (8), dan seterusnya menurut apa yang paling
           sering ditanyakan pemakai sungguhan
```

Fondasinya sudah berdiri. Nilainya sudah terasa sejak hari pertama: uji yang baru ditulis
langsung menemukan satu cacat nyata pada fitur yang sudah dianggap selesai.
