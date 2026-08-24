# Alur Fitur GROSIRA

Delapan diagram yang menggambarkan cara aplikasi ini bekerja — bukan daftar menu,
melainkan jalur yang benar-benar dilalui barang, uang, dan dokumen di dalamnya.

Untuk *apa* yang tersedia, lihat [TINJAUAN.md](TINJAUAN.md). Untuk *mengapa* sebuah
keputusan diambil, lihat bagian "Keputusan rancangan" di [README.md](README.md).
Dokumen ini menjawab pertanyaan ketiga: *apa yang terjadi kalau tombol ini ditekan*.

---

## 1. Peta modul: apa yang mengalir ke mana

Yang penting di sini bukan kotaknya, melainkan panahnya — setiap panah adalah
perpindahan nyata yang tercatat di basis data.

```mermaid
flowchart LR
    subgraph MASTER["Master data"]
        PRD["Barang + satuan"]
        HRG["Aturan harga"]
        PLG["Pelanggan"]
        PMS["Pemasok"]
    end

    subgraph MASUK["Barang masuk"]
        PB["Pesanan pembelian"]
        PN["Penerimaan"]
    end

    subgraph KELUAR["Barang keluar"]
        NOTA["Kasir / Nota"]
        SJ["Surat jalan"]
    end

    STOK[("Kartu stok + saldo")]
    PIUTANG["Piutang"]
    HUTANG["Hutang"]
    LACI["Shift kasir + mutasi kas"]
    LAP["Laporan"]

    PMS --> PB
    PB -->|"barang datang, boleh bertahap"| PN
    PN -->|"stok masuk, HPP diperbarui"| STOK
    PN -->|"tagihan per kedatangan"| HUTANG

    PRD --> NOTA
    HRG -->|"menentukan harga jual"| NOTA
    PLG --> NOTA

    NOTA -->|"stok keluar"| STOK
    NOTA -->|"nota tempo"| PIUTANG
    NOTA -->|"tunai masuk laci"| LACI
    NOTA -->|"barang perlu diantar"| SJ

    PIUTANG -->|"pelunasan tunai"| LACI
    HUTANG -->|"pembayaran ke pemasok"| LACI

    STOK --> LAP
    PIUTANG --> LAP
    HUTANG --> LAP
    LACI --> LAP
```

Perhatikan bahwa **surat jalan tidak punya panah ke kartu stok**. Barang sudah keluar
saat nota dibuat; surat jalan hanya membuktikan perpindahan tangan. Kalau ia ikut
memotong stok, satu barang akan terhitung keluar dua kali.

---

## 2. Menyimpan nota: satu input, empat pembaruan

Klaim diagram ini: seluruh akibat sebuah nota terjadi di dalam **satu transaksi basis
data**. Tidak ada keadaan setengah jadi — stok berkurang tapi nota tidak tersimpan,
atau sebaliknya.

```mermaid
flowchart TD
    A["Pindai barcode atau cari barang"] --> B["Baris keranjang:<br/>barang + satuan + qty"]
    B --> C{"Harga diketik manual?"}
    C -->|tidak| D["cek-harga ke server"]
    C -->|ya| E{"Masih di atas<br/>harga minimum?"}
    E -->|tidak| F["Ditolak, nota tidak jadi"]
    E -->|ya| G["Harga terisi"]
    D --> G

    G --> H{"Internet tersambung?"}
    H -->|tidak| I["Antre di perangkat<br/>dengan idempotencyKey"]
    I -->|"koneksi kembali"| J["Kirim antrean"]
    H -->|ya| K["Kirim nota"]
    J --> K

    K --> L{"Kunci idempotensi<br/>sudah pernah masuk?"}
    L -->|ya| M["Kembalikan nota lama.<br/>Tidak ada yang berubah dua kali"]
    L -->|tidak| N[["Buka transaksi basis data"]]

    N --> O["Stok keluar + baris kartu stok"]
    N --> P["Piutang, bila metode Tempo"]
    N --> Q["Laba per baris dari HPP saat itu"]
    N --> R["Nota tersimpan,<br/>menempel ke shift yang terbuka"]

    O --> S{"Semua langkah berhasil?"}
    P --> S
    Q --> S
    R --> S

    S -->|"tidak — stok kurang<br/>atau limit kredit lewat"| T["Batal seluruhnya.<br/>Tidak ada yang tersimpan setengah"]
    S -->|ya| U["Nota tersimpan, struk 80 mm tercetak"]
```

---

## 3. Bagaimana sistem memilih harga

Ini bagian yang paling banyak jenjangnya, dan yang paling mudah salah kalau diingat
manusia. Dua sumbu kekhususan diperiksa sekaligus: **siapa yang membeli** dan **apa
satuannya**. Sumbu "siapa" selalu menang lebih dulu.

```mermaid
flowchart TD
    S["Baris nota:<br/>barang, satuan, qty, pelanggan"] --> F["Saring aturan yang berlaku:<br/>aktif · dalam masa berlaku ·<br/>qty minimum terpenuhi ·<br/>satuan cocok atau berlaku semua satuan"]

    F --> T1{"1a · pelanggan ini<br/>+ satuan ini"}
    T1 -->|ada| P["Pakai harga aturan itu"]
    T1 -->|tidak| T2{"1b · pelanggan ini<br/>satuan apa pun"}
    T2 -->|ada| P
    T2 -->|tidak| T3{"2a · level pelanggan<br/>+ satuan ini"}
    T3 -->|ada| P
    T3 -->|tidak| T4{"2b · level pelanggan<br/>satuan apa pun"}
    T4 -->|ada| P
    T4 -->|tidak| T5{"3a · semua pelanggan<br/>+ satuan ini"}
    T5 -->|ada| P
    T5 -->|tidak| T6{"3b · semua pelanggan<br/>satuan apa pun"}
    T6 -->|ada| P
    T6 -->|tidak| DSR["Harga jual dasar barang"]

    P --> MIN{"Hasilnya di bawah<br/>harga minimum barang?"}
    DSR --> MIN
    MIN -->|ya| NAIK["Dinaikkan ke harga minimum"]
    MIN -->|tidak| OK["Harga per satuan dasar"]
    NAIK --> OK
    OK --> X["x faktor satuan<br/>= harga yang tampil di kasir"]
```

Dua hal yang tidak terlihat di gambar tapi berlaku di setiap tingkat:

- Bila beberapa aturan cocok pada satu tingkat, **yang diambil adalah ambang kuantitas
  terbesar yang terpenuhi**. Aturan "mulai 100 pcs" mengalahkan "mulai 10 pcs" saat
  membeli 150.
- Aturan yang terikat satuan membuat **beli 1 dus berbeda dari beli 48 pcs**, walaupun
  jumlah barangnya sama. Itulah gunanya sumbu kedua.

---

## 4. Dari pesanan sampai tagihan

Satu pesanan bisa datang berkali-kali, dan setiap kedatangan melahirkan tagihannya
sendiri. Perhatikan gelung `Sebagian` yang kembali ke atas.

```mermaid
flowchart TD
    A["Buat pesanan pembelian"] --> B{"Sudah ada barang<br/>yang diterima?"}
    B -->|belum| C["Boleh diubah isinya<br/>atau dibatalkan, alasan wajib"]
    B -->|sudah| D["Terkunci.<br/>Koreksi lewat retur pembelian"]

    A --> E["Barang datang — isi kuantitas<br/>yang benar-benar tiba"]
    E --> V{"Melebihi sisa pesanan?"}
    V -->|ya| W["Ditolak. Kelebihan kiriman<br/>dicatat sebagai pesanan baru"]
    V -->|tidak| F[["Satu transaksi basis data"]]

    F --> G["Stok masuk"]
    F --> H["HPP rata-rata bergerak diperbarui"]
    F --> I["Dokumen penerimaan tercatat"]
    F --> J["Hutang sebesar yang datang.<br/>Tempo dihitung dari tanggal tiba,<br/>bukan tanggal pesanan"]

    I --> K{"Seluruh baris sudah lengkap?"}
    K -->|belum| L["Status: Sebagian"]
    L --> E
    K -->|sudah| M["Status: Diterima"]
```

---

## 5. Semua pintu masuk perubahan stok

Klaim diagram ini: **hanya ada satu pintu**. Setiap perubahan saldo menulis satu baris
kartu stok, sehingga selisih opname selalu bisa ditelusuri ke dokumen penyebabnya.

```mermaid
flowchart LR
    A["Penerimaan pembelian"] -->|"masuk"| L
    B["Nota penjualan"] -->|"keluar"| L
    C["Retur penjualan"] -->|"masuk, memakai HPP<br/>yang tersimpan di baris nota"| L
    D["Retur pembelian"] -->|"keluar, memakai HPP<br/>rata-rata yang berlaku kini"| L
    E["Opname"] -->|"selisih fisik vs sistem"| L
    F["Pembatalan nota"] -->|"masuk sebagai Penyesuaian"| L

    L["LayananStok<br/>satu-satunya pintu"] --> M[("stok + kartu_stok")]

    G["Surat jalan"] -.->|"sengaja tidak menyentuh stok"| M
```

Retur penjualan memakai harga pokok **saat barang itu keluar**, bukan harga pokok hari
ini — supaya rata-rata bergerak tidak ikut bergeser hanya karena ada barang yang balik.

---

## 6. Retur atau pembatalan: dua hal yang sengaja dipisah

Pertanyaan yang memutuskan bukan "seberapa besar kesalahannya", melainkan **apakah
barangnya benar-benar kembali ke rak**.

```mermaid
flowchart TD
    Q{"Barangnya benar-benar<br/>kembali ke rak?"}
    Q -->|"ya"| R["Retur penjualan"]
    Q -->|"tidak — notanya salah catat,<br/>barang terpindai dua kali"| B["Pembatalan nota"]

    R --> R1["Stok masuk, jenis: Retur"]
    R --> R2["Nilainya muncul di laporan retur"]
    R --> R3["Piutang dipotong dulu;<br/>hanya kelebihannya jadi uang kembali"]
    R --> R4["Nota asli tetap utuh,<br/>retur jadi dokumen tersendiri"]

    B --> B1["Stok masuk, jenis: Penyesuaian"]
    B --> B2["Tidak muncul di laporan retur"]
    B --> B3["Piutangnya dibatalkan seluruhnya"]
    B --> B4["Hanya Pemilik atau Admin,<br/>alasan wajib diisi"]

    R1 --> K[("kartu_stok")]
    B1 --> K

    B -.->|"nota sudah pernah diretur,<br/>atau piutangnya sudah dibayar sebagian"| X["Pembatalan ditolak.<br/>Uang yang sudah masuk tidak bisa<br/>dianggap tidak pernah ada"]
```

Kartu stok membedakan keduanya lewat kolom `jenis`, sehingga laporan retur tidak ikut
kotor oleh kesalahan pengetikan.

---

## 7. Surat jalan bergerak satu arah

Tiap langkah menuliskan waktu yang tidak boleh dikarang, jadi statusnya tidak bisa
melompat atau mundur.

```mermaid
stateDiagram-v2
    [*] --> Disiapkan: dibuat dari nota, boleh sebagian isinya
    Disiapkan --> Dikirim: sopir berangkat, waktu kirim dicatat
    Dikirim --> Diterima: nama penerima wajib diisi
    Disiapkan --> Batal: alasan wajib, kuantitas kembali tersedia
    Dikirim --> Batal: alasan wajib, kuantitas kembali tersedia
    Diterima --> [*]
    Batal --> [*]

    note right of Diterima
        Tidak bisa dibatalkan.
        Barang sudah di tangan pelanggan,
        koreksinya lewat retur penjualan.
    end note
```

Satu nota boleh diantar bertahap; sisa yang belum masuk surat jalan tetap terhitung dan
bisa dibuatkan surat jalan berikutnya.

---

## 8. Shift kasir: uang yang benar-benar lewat laci

Klaim diagram ini: yang dihitung bukan seluruh omzet, melainkan hanya uang yang
sungguh-sungguh berpindah lewat laci.

```mermaid
flowchart TD
    A["Buka shift + modal awal"] --> B["Nota menempel ke shift<br/>yang sedang terbuka"]
    B --> C["Tutup shift:<br/>kasir menghitung uang di laci"]

    C --> D["Kas seharusnya"]
    D --> E["+ modal awal<br/>+ penjualan tunai<br/>+ pelunasan piutang tunai<br/>+ kas masuk lain<br/>− uang kembali karena retur<br/>− kas keluar lain"]
    E --> F["Selisih = kas fisik − kas seharusnya"]
    F --> G["Disimpan sebagai cuplikan tetap.<br/>Rekap semalam tidak berubah<br/>walau nota lama diretur besok"]

    H["QRIS · transfer · penjualan tempo"] -.->|"tidak pernah lewat laci"| D
    I["Beli galon, bayar parkir, kasbon —<br/>wajib dicatat sebagai mutasi kas<br/>dengan kategori dan keterangan"] --> E

    B -.->|"kasir lupa membuka shift"| J["Nota tetap tersimpan tanpa shift,<br/>dan tetap ikut dihitung saat penutupan<br/>lewat rentang waktu kasirnya"]
    J --> C
```

Tanpa pencatatan mutasi kas, setiap pengeluaran kecil muncul sebagai selisih kurang saat
tutup shift — seolah kasirnya yang salah hitung.

---

## Yang sengaja tidak ada di alur mana pun

Berguna diketahui saat membaca diagram di atas, karena ketiadaannya sering disangka
kelalaian gambar:

| Tidak ada | Alasannya |
| --------- | --------- |
| Panah dari surat jalan ke stok | Barang sudah keluar saat nota dibuat |
| Persetujuan berjenjang | Penjagaan memakai peran, bukan alur persetujuan |
| Transfer stok antar gudang | Gudang masih murni master data; stok dihitung per cabang |
| Pembayaran campuran | Satu nota masih satu metode bayar |
| Promo harga berjangka | Kolomnya ada dan disaring benar, tetapi indeks unik masih menolak promo untuk sasaran yang sama dengan harga berjalan |
