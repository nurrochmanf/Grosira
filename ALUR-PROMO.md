# Promo Kuantitas — Yang Sudah Bisa Hari Ini

Dokumen ini menggambarkan satu hal saja: **promo berdasarkan kuantitas beli, sebatas
yang sudah berjalan sekarang.** Tidak ada rencana di sini, tidak ada fitur yang
diandaikan — hanya jalur yang bisa ditempuh hari ini beserta batasnya.

Untuk alur aplikasi secara umum, lihat [ALUR-GROSIRA.md](ALUR-GROSIRA.md).
Untuk daftar fitur dan rekomendasi lanjutan, lihat [TINJAUAN.md](TINJAUAN.md).

---

## 1. Bentuk promo mana yang sudah tertangani

Mulai dari sini. Diagram ini memisahkan apa yang tinggal diisi lewat halaman Harga dari
apa yang masih perlu dibangun.

```mermaid
flowchart TD
    Q0["Promo apa yang ingin dijalankan?"] --> Q1{"Bentuknya:<br/>harga berubah, atau<br/>barang bertambah?"}

    Q1 -->|"harga berubah"| Q2{"Bergantung pada<br/>satu barang saja?"}
    Q1 -->|"barang bertambah<br/>(beli 12 gratis 1)"| N1["BELUM ADA.<br/>Butuh baris nota berharga nol<br/>yang stoknya tetap keluar"]

    Q2 -->|"ya"| Q3{"Perlu dibatasi<br/>rentang tanggal?"}
    Q2 -->|"tidak — gabungan<br/>beberapa barang"| N2["BELUM ADA.<br/>Harga harus dihitung setingkat<br/>keranjang, bukan per baris"]

    Q3 -->|"tidak"| Y1["SUDAH BISA.<br/>Isi lewat halaman Harga"]
    Q3 -->|"ya"| N3["BELUM BISA.<br/>Kolomnya ada dan disaring benar,<br/>tetapi indeks unik menolaknya"]

    Y1 --> Y2{"Potongannya ingin<br/>terlihat pelanggan?"}
    Y2 -->|"tidak apa-apa<br/>harga langsung turun"| OK["Selesai — pakai aturan harga<br/>dengan ambang kuantitas"]
    Y2 -->|"harus tampil sebagai<br/>baris diskon di nota"| N4["BELUM ADA.<br/>Nota hanya menampilkan harga akhir"]
```

Ringkasnya: **"beli banyak jadi lebih murah" sudah bisa.** Yang belum adalah barang
gratis, promo bertanggal, potongan yang terlihat, dan paket lintas barang.

---

## 2. Cara menyusun promo kuantitas

Langkah yang benar-benar ditempuh operator di halaman **Harga**, beserta setiap
penolakan yang mungkin muncul.

```mermaid
flowchart TD
    A["Buka halaman Harga"] --> B["Pilih barang"]
    B --> C["Aturan baru"]

    C --> D["Berlaku untuk:<br/>semua pelanggan · level harga · satu pelanggan"]
    D --> E["Satuan:<br/>semua satuan, atau satu satuan tertentu"]
    E --> F["Mulai dari — ambang kuantitas"]
    F --> G["Harga per satuan itu"]
    G --> H["Masa berlaku dan status aktif"]

    H --> V1{"Level dan pelanggan<br/>diisi dua-duanya?"}
    V1 -->|ya| X1["Ditolak: pilih salah satu.<br/>Harga khusus pelanggan sudah<br/>lebih spesifik daripada levelnya"]
    V1 -->|tidak| V2{"Setara harga per satuan dasar<br/>di bawah harga minimum barang?"}

    V2 -->|ya| X2["Ditolak, dengan angka setaranya.<br/>Bukan dinaikkan diam-diam saat menjual"]
    V2 -->|tidak| V3{"Sudah ada aturan dengan<br/>sasaran yang persis sama?"}

    V3 -->|ya| X3["Ditolak: dua aturan kembar membuat<br/>harga mana yang menang jadi kebetulan"]
    V3 -->|tidak| S["Tersimpan"]

    S --> P["Panel 'Coba dulu' di kanan layar<br/>langsung menampilkan harga tiap satuan"]
    P --> R["Kasir memakainya pada nota berikutnya"]
```

Perhatikan **panel pratinjau** di langkah terakhir: akibat sebuah aturan terlihat di
layar yang sama tempat aturannya diketik, sebelum pelanggan yang menemukannya lebih
dulu.

---

## 3. Bagaimana ambang kuantitas dipilih saat transaksi

Bagian ini mekanisme, bukan tata cara. Yang menentukan bukan urutan baris di basis
data, melainkan dua penyaringan berurutan.

```mermaid
flowchart TD
    A["Baris nota:<br/>barang, satuan, qty"] --> B["Ubah ke satuan dasar<br/>qty x faktor satuan"]
    B --> C["Saring aturan yang berlaku:<br/>aktif · dalam masa berlaku ·<br/>satuan cocok atau berlaku semua satuan ·<br/>qty_min_dasar &lt;= qty dasar baris ini"]

    C --> D{"Ada yang lolos?"}
    D -->|tidak| E["Harga jual dasar barang"]
    D -->|ya| F["Kelompokkan menurut sasaran:<br/>pelanggan → level → umum"]

    F --> G["Ambil kelompok paling spesifik<br/>yang terisi"]
    G --> H["Di dalamnya, ambil<br/>qty_min_dasar TERBESAR"]
    H --> I["Harga aturan itu dipakai"]

    E --> J{"Di bawah harga minimum?"}
    I --> J
    J -->|ya| K["Dinaikkan ke harga minimum"]
    J -->|tidak| L["Harga per satuan dasar"]
    K --> L
    L --> M["x faktor satuan<br/>= harga di layar kasir"]
```

Kalimat kuncinya: **ambang terbesar yang terpenuhi, bukan yang pertama ditemukan.**
Itulah yang membuat jenjang bertingkat berperilaku seperti yang diharapkan.

---

## 4. Contoh nyata, dengan angka

Tiga aturan pada satu barang, semuanya untuk pembeli umum dan semua satuan:

| Aturan | Mulai dari | Harga per pcs |
| ------ | ---------- | ------------- |
| — | harga dasar barang | Rp 3.000 |
| A | 10 pcs | Rp 2.900 |
| B | 50 pcs | Rp 2.800 |
| C | 100 pcs | Rp 2.700 |

Hasil di kasir:

| Pelanggan membeli | Aturan yang menang | Harga | Total |
| ----------------- | ------------------ | ----- | ----- |
| 5 pcs | tidak ada yang tercapai | Rp 3.000 | Rp 15.000 |
| 10 pcs | A | Rp 2.900 | Rp 29.000 |
| 60 pcs | B — bukan A | Rp 2.800 | Rp 168.000 |
| 150 pcs | C | Rp 2.700 | Rp 405.000 |

Perilaku ini dikunci oleh uji
[`Diambil_ambang_kuantitas_terbesar_yang_terpenuhi`](backend/Grosira.Tests/UjiLayananHarga.cs),
jadi tidak bisa rusak diam-diam.

### Ambang bisa dipasang pada satuan tertentu

Karena ambang dan satuan adalah dua sumbu terpisah, "beli minimal 1 dus" berbeda dari
"beli minimal 48 pcs":

```mermaid
flowchart LR
    A["Aturan: satuan = dus,<br/>mulai dari 1 dus,<br/>harga Rp 132.000"] --> B{"Pelanggan membeli apa?"}
    B -->|"1 dus"| C["Rp 132.000<br/>sumber: Umum per satuan"]
    B -->|"48 botol satuan"| D["Rp 144.000<br/>sumber: Dasar"]
```

Jumlah barangnya sama — 48 botol. Yang membedakan hanya satuan yang dipakai saat
menjual, dan itu memang perbedaan nyata di gudang: 48 botol eceran dilayani satu per
satu dari rak, satu dus diangkat sekali.

---

## 5. Batas yang perlu diketahui

| Batas | Akibat di lapangan | Sudah tercatat di |
| ----- | ------------------ | ----------------- |
| Promo bertanggal untuk sasaran yang sama dengan harga berjalan ditolak indeks unik | Tidak bisa membuat "minggu ini saja Rp 2.700" di atas harga berjalan Rp 2.900 | Uji `BATASAN_promo_berjangka_pada_sasaran_yang_sama_masih_ditolak` |
| Nota hanya menyimpan harga akhir | Pelanggan tidak melihat berapa yang ia hemat; struk tidak menampilkan baris potongan | — |
| Harga tidak pernah turun di bawah harga minimum | Promo yang terlalu dalam ditolak saat disimpan, bukan dibiarkan lalu dinaikkan diam-diam | Uji `Harga_tidak_pernah_turun_di_bawah_harga_minimum` |
| Ambang dihitung per baris nota | Membeli 6 pcs lalu 6 pcs lagi sebagai dua baris tidak mencapai ambang 12 | — |
| Tidak ada barang gratis | "Beli 12 gratis 1" belum bisa dinyatakan sama sekali | — |
| Tidak ada paket lintas barang | Harga masih dihitung per baris, bukan setingkat keranjang | — |

Baris keempat layak diperhatikan: kasir yang memasukkan barang yang sama dua kali dalam
satuan yang sama akan **digabung** menjadi satu baris, sehingga ambangnya tercapai. Tetapi
bila satuannya berbeda — 6 pcs dan 1 renceng — keduanya menjadi baris terpisah dan
ambangnya dihitung sendiri-sendiri.
