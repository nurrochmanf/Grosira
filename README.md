# GROSIRA — Aplikasi Manajemen Toko Grosir

Implementasi awal dari pitch deck GROSIRA: PostgreSQL + .NET 8 Web API + React (Vite) & Bootstrap 5.

Fokus versi ini adalah tulang punggung yang paling menentukan di lapangan — kasir cepat,
harga bertingkat yang tidak bisa ditawar di bawah minimum, kartu stok yang bisa ditelusuri,
piutang dengan umur dan pengingat, serta laporan laba yang siap saat itu juga.

---

## Isi repositori

```
grosira/
├── db/
│   ├── 001_schema.sql        skema tabel, view laporan, fungsi penomoran
│   ├── 002_seed.sql          data contoh (produk, satuan, harga bertingkat, pelanggan)
│   ├── 003_gudang.sql        tabel gudang (master data, referensi di bawah cabang)
│   ├── 004_hutang.sql        hutang dagang ke pemasok + pembayarannya
│   ├── 005_seed_lengkap.sql  data demo besar (opsional, menimpa data lama)
│   ├── 006_shift_retur.sql   shift kasir (serah terima kas) + retur dua arah
│   └── 007_kas_batal_pengguna.sql  mutasi kas di luar penjualan + pembatalan nota
├── backend/Grosira.Api/
│   ├── Domain/               entitas
│   ├── Data/                 DbContext + pembuatan pengguna demo
│   ├── Services/             harga bertingkat, kartu stok, posting penjualan, penomoran
│   ├── Controllers/          endpoint REST
│   └── Auth/                 JWT
└── frontend/
    └── src/
        ├── pages/            Kasir, Nota, Shift, Retur, Dasbor, Stok, Gudang, Produk,
        │                     Pelanggan, Pemasok, Pembelian, Piutang, Hutang, Laporan,
        │                     Struk (cetak)
        ├── components/       kerangka aplikasi (menu, status koneksi)
        └── lib/              klien API + antrean nota offline
```

---

## Menjalankan

### 1. Basis data

```bash
createdb grosira
psql -d grosira -f db/001_schema.sql
psql -d grosira -f db/002_seed.sql
psql -d grosira -f db/003_gudang.sql
psql -d grosira -f db/004_hutang.sql
psql -d grosira -f db/006_shift_retur.sql
psql -d grosira -f db/007_kas_batal_pengguna.sql
```

Pada basis data yang sudah terlanjur jalan, `006` dan `007` cukup dijalankan sendiri —
keduanya hanya menambah tabel dan kolom baru, tanpa menyentuh data yang sudah ada.

Untuk mencoba aplikasi dengan data yang ramai — 63 barang, 56 pelanggan, 55 pemasok,
62 pesanan pembelian, dan 240 nota penjualan tersebar di tiga bulan terakhir — jalankan
seed demo berikut. **Berkas ini mengosongkan seluruh data master dan transaksi lebih
dulu** (cabang, pengguna, dan level harga tetap dipertahankan), jadi jangan dipakai di
basis data toko sungguhan:

```bash
psql -d grosira -f db/005_seed_lengkap.sql
```

Transaksinya dibangkitkan berurutan menurut waktu, sehingga kartu stok, saldo berjalan,
harga pokok rata-rata bergerak, piutang, dan hutang tetap masuk akal bila ditelusuri
satu per satu.

Atau dengan Docker — `docker-compose.yml` memasang folder `db/` sebagai skrip inisialisasi,
sehingga kedua berkas dijalankan otomatis (berurutan) saat wadah pertama kali dibuat:

```bash
docker compose up -d db
docker compose logs -f db     # tunggu sampai "database system is ready"
```

Untuk mengulang dari nol: `docker compose down -v && docker compose up -d db`.

### 2. API

```bash
cd backend/Grosira.Api
dotnet restore
dotnet run --urls http://localhost:5080
```

Swagger tersedia di `http://localhost:5080/swagger` saat mode Development.

**Kredensial tidak ditaruh di `appsettings.json`.** Berkas itu ikut masuk repositori,
jadi isinya hanya penanda tempat. Nilai sebenarnya diletakkan di berkas yang diabaikan
git:

```bash
cd backend/Grosira.Api
cp appsettings.Development.json.contoh appsettings.Development.json
# lalu sesuaikan sandi basis data dan Jwt:Key di berkas hasil salinan
```

Saat dipasang di server, pakai variabel lingkungan — nilainya menimpa berkas mana pun:

```bash
ConnectionStrings__Grosira="Host=...;Database=grosira;Username=...;Password=..."
Jwt__Key="<acak, minimal 32 karakter>"
```

`Jwt:Key` yang masih berisi penanda bawaan harus diganti sebelum aplikasi dipakai
orang lain — kunci itu yang menentukan siapa saja yang bisa memalsukan sesi masuk.

Saat pertama kali dijalankan, API membuat dua pengguna demo:

| Nama pengguna | Sandi        | Peran   |
| ------------- | ------------ | ------- |
| `pemilik`     | `grosira123` | Pemilik |
| `kasir`       | `grosira123` | Kasir   |

### 3. Frontend

```bash
cd frontend
npm install
npm run dev
```

Buka `http://localhost:5173`. Permintaan `/api` diteruskan ke `localhost:5080` lewat proxy Vite.

---

## Keputusan rancangan yang perlu diketahui

**Semua harga dan stok disimpan per satuan dasar.** Satuan jual (pcs / lusin / dus) hanya
lapisan tampilan dengan faktor konversi. Ini mencegah kelas kesalahan yang paling sering
terjadi di toko grosir: satu dus tercatat sebagai satu pcs.

**Harga dipilih sistem, bukan diingat kasir.** `LayananHarga` memilih aturan dari yang paling
spesifik: harga khusus pelanggan → harga level (Eceran/Grosir/Agen) → harga umum → harga dasar
produk. Di setiap tingkat diambil rentang kuantitas terbesar yang terpenuhi. Harga tidak
pernah turun di bawah `harga_minimum`, termasuk saat kasir mengetik harga manual.

**Setiap perubahan stok menulis satu baris kartu stok.** `LayananStok` adalah satu-satunya
pintu masuk perubahan saldo, sehingga selisih opname selalu bisa ditelusuri ke dokumen
penyebabnya. Harga pokok memakai rata-rata bergerak dan diperbarui saat penerimaan barang.

**Satu input, empat pembaruan.** `LayananPenjualan.BuatAsync` menjalankan pengurangan stok,
pencatatan piutang, perhitungan laba, dan penyimpanan nota dalam satu transaksi basis data.
Jika satu langkah gagal (misalnya stok tidak cukup atau limit kredit terlampaui), tidak ada
yang tersimpan setengah jalan.

**Offline ditangani di dua sisi.** Frontend menyimpan nota ke perangkat saat `navigator.onLine`
bernilai false, lalu mengirimnya lewat `POST /api/penjualan/sinkron` ketika koneksi kembali.
Setiap nota membawa `idempotencyKey`; server menolak nota yang kuncinya sudah pernah masuk,
sehingga pengiriman ganda tidak melahirkan nota kembar.

**Retur tidak pernah mengubah nota aslinya.** Nota dan pesanan pembelian tetap utuh
sebagai bukti apa yang benar-benar terjadi hari itu; retur adalah dokumen tersendiri
yang mengoreksi stok, uang, dan laba. Kuantitas yang boleh diretur karena itu selalu
dihitung sebagai "yang keluar dulu, dikurangi yang sudah pernah kembali", sehingga
satu nota bisa diretur bertahap tanpa pernah melebihi isinya.

**Barang yang kembali masuk dengan harga pokoknya sendiri.** Retur penjualan
mengembalikan stok memakai `hpp_dasar` yang tersimpan di baris nota — harga pokok
saat barang itu keluar, bukan harga pokok hari ini — supaya rata-rata bergerak tidak
ikut bergeser hanya karena ada barang yang balik. Retur pembelian sebaliknya keluar
memakai rata-rata yang berlaku sekarang, sama seperti jalur keluar lainnya, dan
ditolak bila stoknya tidak cukup karena barangnya sudah telanjur terjual.

**Uang retur mengikuti cara nota itu dibayar.** Nota tempo memotong piutang lebih
dulu karena uangnya memang belum pernah diterima; hanya kelebihannya — bila piutang
sudah telanjur lunas — yang dikembalikan sebagai uang. Nota tunai, QRIS, dan transfer
langsung menjadi uang kembali. Retur pembelian memotong hutang yang belum dibayar.

**Kas shift dihitung dari uang yang benar-benar masuk laci.** Kas seharusnya = modal
awal + penjualan tunai + pelunasan piutang tunai + kas masuk lain − uang yang
dikembalikan karena retur − kas keluar lain. QRIS, transfer, dan penjualan tempo tidak
pernah lewat laci, jadi tidak ikut dihitung meski tetap ditampilkan sebagai keterangan.
Angka penutupan disimpan sebagai cuplikan tetap, sehingga rekap kas semalam tidak
berubah bila nota lama diretur besok.

**Uang keluar laci di luar penjualan wajib dicatat.** Beli galon, bayar parkir, kasbon
karyawan, setoran ke pemilik — semuanya masuk `kas_mutasi` dengan kategori dan
keterangan yang wajib diisi. Tanpa ini, setiap pengeluaran semacam itu muncul sebagai
selisih kurang saat tutup shift, seolah kasirnya yang salah hitung. Keterangan
diwajibkan karena itulah satu-satunya penjelas ke mana uang itu pergi saat catatannya
dibaca berbulan-bulan kemudian.

**Pembatalan nota berbeda dari retur, dan sengaja dipisah.** Retur berarti barang
benar-benar kembali ke rak dan nilainya pantas muncul di laporan retur; pembatalan
berarti transaksinya tidak pernah terjadi — salah ketik, barang terpindai dua kali.
Mencampur keduanya membuat laporan retur ikut kotor oleh kesalahan pengetikan. Karena
itu nota yang sudah pernah diretur tidak bisa dibatalkan, dan nota yang piutangnya
sudah dibayar sebagian juga tidak: uang yang sudah masuk tidak bisa dianggap tidak
pernah ada. Barang dari nota batal kembali ke stok sebagai `Penyesuaian`, bukan
`Retur`, supaya kartu stok pun membedakan keduanya. Nota batal tetap tersimpan utuh
beserta alasan dan nama pembatalnya, dan pembatalan hanya bisa dilakukan Pemilik atau
Admin — bukan orang yang membuat notanya sendiri.

**Pengguna dinonaktifkan, tidak pernah dihapus,** supaya nota lama tetap menunjuk ke
nama kasir yang benar. Sistem menolak perubahan yang menyisakan cabang tanpa Pemilik
aktif, dan seorang pengguna tidak bisa mengubah peran atau menonaktifkan akunnya
sendiri — dua jalan paling mudah untuk mengunci diri keluar dari aplikasinya sendiri.

**Shift tidak menghalangi penjualan.** Nota menempel ke shift yang sedang terbuka,
tapi kasir yang lupa membuka shift tetap bisa menyimpan nota. Saat penutupan, nota
tanpa shift yang dibuat kasir yang sama di rentang waktu itu tetap ikut dihitung —
kelalaian administrasi tidak boleh membuat uangnya hilang dari perhitungan.

**Angka laporan: kotor dan bersih dipisah dengan sengaja.** Rekap harian menampilkan
omzet kotor, nilai retur, lalu omzet dan laba bersih berdampingan — pemilik perlu
melihat berapa yang kembali, bukan hanya hasil akhirnya. Laporan laba per barang
justru langsung bersih, karena pertanyaannya "barang mana yang benar-benar
menghasilkan" dan barang yang balik lagi tidak menghasilkan apa-apa; kuantitas yang
diretur tetap ditampilkan di kolomnya sendiri. Komposisi cara bayar, omzet per
kategori, jam sibuk, dan pelanggan teratas masih memakai angka kotor.

**Nomor dokumen dibuat di basis data** lewat fungsi `nomor_berikutnya()` dengan
`INSERT ... ON CONFLICT DO UPDATE`, agar aman ketika beberapa kasir menyimpan nota bersamaan.

**Cetak struk lewat dialog print browser, bukan ESC/POS langsung.** Setelah nota
tersimpan, kasir otomatis membuka tab baru berisi struk berukuran 80mm dan langsung
memicu `window.print()`. Ini cocok untuk printer thermal yang sudah ter-pasang sebagai
printer sistem Windows/macOS/Linux (driver bawaan produsen), tapi tidak mengirim
perintah ESC/POS mentah lewat port serial/USB — jadi tidak bisa dipakai untuk printer
yang belum ter-install sebagai printer sistem.

**Harga pokok memakai rata-rata bergerak, bukan FIFO.** Bila 10 sak gula masuk seharga
600.000 lalu 5 sak lagi seharga 650.000, harga pokok menjadi
(6.000.000 + 3.250.000) ÷ 15 = 616.667 per sak, dan penjualan berikutnya memakai angka
itu untuk menghitung laba. Nilai persediaan tetap cocok dengan uang yang keluar, tetapi
satu unit tidak bisa ditelusuri ke kiriman tertentu — kolom `batch_kode` dan
`kedaluwarsa` di `pembelian_baris` belum dipakai untuk melacak sisa per batch.

**Hutang lahir saat barang diterima, bukan saat pesanan dibuat.** `POST
/api/pembelian/{id}/terima` menulis stok, harga pokok, dan satu baris `hutang` dalam
transaksi yang sama, sejalan dengan saat kewajiban bayar benar-benar muncul. Batasan
`UNIQUE (pembelian_id)` menjaga satu pesanan hanya melahirkan satu hutang.

**Warna grafik dipilih berdasarkan tugas datanya, bukan selera.** Grafik yang
membandingkan besaran (omzet per kategori, jam paling ramai) memakai satu warna;
warna berbeda hanya dipakai ketika deretnya memang identitas yang berbeda (omzet
lawan laba, komposisi cara bayar). Urutan warna di `frontend/src/lib/grafik.js`
tetap dan tidak pernah diputar ulang, sehingga satu metode bayar selalu memakai
warna yang sama walaupun saringan tanggal mengubah jumlah deret yang tampil.
Urutan tersebut sudah diuji keterbacaannya untuk mata dengan buta warna.

**Ekspor PDF disusun dari data yang sama dengan tabel di layar** lewat
`frontend/src/lib/pdf.js`, dan angkanya dikirim dalam bentuk teks yang sudah jadi —
supaya tidak mungkin muncul selisih format antara yang dilihat di layar dan yang
tercetak.

**Gudang murni master data referensi di versi ini.** Tabel `gudang` mencatat lokasi
penyimpanan di bawah satu cabang, tapi stok, kartu stok, kasir, pembelian, dan opname
masih dihitung per cabang seperti sebelumnya — belum ada pemilihan gudang per transaksi.

---

## Peta endpoint

| Metode | Jalur                          | Keterangan                              |
| ------ | ------------------------------ | --------------------------------------- |
| POST   | `/api/auth/masuk`              | Masuk, mengembalikan JWT                |
| GET    | `/api/produk?q=`               | Cari barang (nama, kode, barcode)       |
| GET    | `/api/produk/barcode/{kode}`   | Ambil barang dari hasil pindai          |
| POST   | `/api/produk`                  | Tambah barang + satuan/konversi UOM     |
| PUT    | `/api/produk/{id}`             | Ubah barang + satuan/konversi UOM       |
| GET    | `/api/kategori`                | Daftar kategori barang                  |
| POST   | `/api/kategori`                | Tambah kategori baru                    |
| GET    | `/api/cabang`                  | Daftar cabang (untuk dropdown gudang)   |
| GET    | `/api/gudang`                  | Daftar gudang                           |
| POST   | `/api/gudang`                  | Tambah gudang                           |
| PUT    | `/api/gudang/{id}`             | Ubah gudang                             |
| GET    | `/api/pelanggan`                | Daftar pelanggan                        |
| POST   | `/api/pelanggan`               | Tambah pelanggan                        |
| PUT    | `/api/pelanggan/{id}`          | Ubah pelanggan                          |
| GET    | `/api/pemasok`                 | Daftar pemasok                          |
| POST   | `/api/pemasok`                 | Tambah pemasok                          |
| PUT    | `/api/pemasok/{id}`            | Ubah pemasok                            |
| POST   | `/api/penjualan/cek-harga`     | Harga untuk kuantitas & pelanggan       |
| POST   | `/api/penjualan`               | Simpan nota                             |
| POST   | `/api/penjualan/sinkron`       | Kirim antrean nota offline              |
| GET    | `/api/penjualan?dari=&sampai=` | Riwayat nota, bisa difilter tanggal     |
| GET    | `/api/penjualan/{id}`          | Detail satu nota (untuk cetak ulang)    |
| POST   | `/api/pembelian`               | Buat pesanan pembelian                  |
| POST   | `/api/pembelian/{id}/terima`   | Terima barang, stok & HPP diperbarui    |
| POST   | `/api/penjualan/{id}/batal`    | Batalkan nota salah catat (Pemilik/Admin) |
| GET    | `/api/pengguna`                | Nama & peran pengguna di cabang sendiri |
| POST   | `/api/pengguna`                | Tambah pengguna (Pemilik/Admin)         |
| PUT    | `/api/pengguna/{id}`           | Ubah nama, peran, status aktif          |
| POST   | `/api/pengguna/{id}/sandi`     | Ganti sandi pengguna                    |
| GET    | `/api/kas/kategori`            | Kategori mutasi kas yang diizinkan      |
| POST   | `/api/kas`                     | Catat uang keluar/masuk laci di luar penjualan |
| GET    | `/api/kas?shiftId=`            | Mutasi kas, bisa disaring per shift     |
| GET    | `/api/shift/aktif`             | Shift yang sedang dipegang, + kas berjalan |
| POST   | `/api/shift/buka`              | Buka shift dengan modal awal            |
| POST   | `/api/shift/{id}/tutup`        | Hitung kas fisik, catat selisih         |
| GET    | `/api/shift?dari=&sampai=`     | Riwayat shift (kasir: miliknya sendiri) |
| GET    | `/api/retur/penjualan/sumber/{penjualanId}` | Isi nota + sisa yang bisa diretur |
| POST   | `/api/retur/penjualan`         | Retur dari pelanggan: stok masuk, piutang/uang dikoreksi |
| GET    | `/api/retur/penjualan`         | Daftar retur penjualan                  |
| GET    | `/api/retur/pembelian/sumber/{pembelianId}` | Isi pesanan + sisa yang bisa diretur |
| POST   | `/api/retur/pembelian`         | Retur ke pemasok: stok keluar, hutang berkurang |
| GET    | `/api/retur/pembelian`         | Daftar retur pembelian                  |
| GET    | `/api/stok/kartu/{produkId}`   | Kartu stok satu produk                  |
| GET    | `/api/stok/menipis`            | Barang di bawah titik pesan ulang       |
| POST   | `/api/stok/opname`             | Opname digital, hitung selisih          |
| GET    | `/api/piutang`                 | Daftar piutang beserta umur             |
| POST   | `/api/piutang/{id}/bayar`      | Catat pembayaran                        |
| GET    | `/api/piutang/{id}/pesan-pengingat` | Teks & tautan pengingat WhatsApp   |
| GET    | `/api/hutang`                  | Daftar hutang ke pemasok beserta umur   |
| GET    | `/api/hutang/ringkasan`        | Rekap umur hutang per ember             |
| POST   | `/api/hutang/{id}/bayar`       | Catat pembayaran hutang                 |
| GET    | `/api/laporan/dasbor`          | Angka hari ini                          |
| GET    | `/api/laporan/harian`          | Rekap per hari                          |
| GET    | `/api/laporan/laba-produk`     | Laba kotor per produk, bisa disaring per barang |
| GET    | `/api/laporan/produk-mati`     | Barang tidak bergerak                   |
| GET    | `/api/laporan/metode-bayar`    | Komposisi cara bayar pada satu rentang  |
| GET    | `/api/laporan/kategori`        | Omzet & laba per kategori barang        |
| GET    | `/api/laporan/jam-sibuk`       | Sebaran transaksi per jam               |
| GET    | `/api/laporan/pelanggan-teratas` | Pelanggan penyumbang omzet terbesar   |

Seluruh endpoint laporan menerima `dari` dan `sampai` (format `YYYY-MM-DD`) sebagai
tanggal setempat. `/api/laporan/harian`, `/api/laporan/metode-bayar`, dan
`/api/laporan/laba-produk` juga menerima `penggunaId` untuk mempersempit ke nota yang
dibuat satu kasir. Retur ikut tersaring memakai kasir nota aslinya, bukan petugas yang
melayani pengembaliannya, supaya koreksinya jatuh pada penjualan yang dibatalkan.

---

## Yang belum ada di versi ini

Deck menyebut delapan modul; yang berikut masih perlu dikerjakan sebelum layak dipakai
toko sungguhan:

- **Multi-cabang penuh** — skema sudah menyimpan `cabang_id` di semua transaksi, tetapi
  transfer stok antar cabang dan dasbor konsolidasi belum dibuat.
- **Batch dan tanggal kedaluwarsa** — kolom sudah ada di `pembelian_baris`, belum ada
  pelacakan sisa per batch maupun peringatan mendekati kedaluwarsa.
- **Identitas toko di struk.** Struk hanya mencetak nama cabang; belum ada tabel
  pengaturan untuk nama toko, alamat, nomor telepon, dan catatan kaki.
- **Pembayaran campuran.** Satu nota hanya punya satu `metode_bayar`, sehingga
  "sebagian transfer, sisanya tunai" belum bisa dicatat.
- **Aturan pembulatan** kembalian ke pecahan uang yang benar-benar ada.
- **PPN** dan diskon/promo otomatis (beli 10 gratis 1, promo berjangka waktu).
- **Retur bertahap ke laporan lain.** Komposisi cara bayar, omzet per kategori, jam
  sibuk, dan pelanggan teratas masih memakai angka sebelum retur.
- **Pengiriman WhatsApp otomatis** — saat ini hanya menyiapkan teks dan tautan `wa.me`;
  pengiriman terjadwal butuh integrasi penyedia pesan.
- **Uji otomatis.** Prioritas pertama sebaiknya `LayananHarga`, `LayananPenjualan`,
  dan `LayananRetur`, karena ketiganya memegang uang.
- **Migrasi EF Core.** Skema saat ini diterapkan lewat berkas SQL; untuk perubahan
  berkelanjutan sebaiknya dipindahkan ke migrasi bernomor.
- **Pembatasan laju** pada endpoint masuk, dan pencatatan audit untuk perubahan harga.
