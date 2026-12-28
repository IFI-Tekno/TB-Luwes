# Rencana TB. Luwes: Sistem Inventori Gudang

UTS Pemrograman Lanjut (ST122). Status: **disetujui dan sudah dikerjakan** (28 Desember 2026), belum diuji di Windows.

Revisi dari kelompok:
1. Login dengan ID dan sandi, akun contoh sudah disiapkan di database.
2. Isi rak paling banyak 100%, peringatan mulai 90%.
3. Barang cacat dari supplier masuk ke area BAD STOCK di gudang.

## 1. Arah baru

Aplikasi berfokus pada satu hal: **mengelola isi gudang**, dari barang masuk sampai barang keluar.

| Dibuang | Dipertahankan | Ditambahkan |
|---|---|---|
| Kasir, struk, poin, pelanggan | Peta WizTree, supplier, foto barang, cadangan data, validasi, WinForms + WebView2 | Login, tabel Rak dan Mutasi, area bad stock, batas 100%, mesin waktu, ramalan habis, daftar belanja, barang mengendap |

### Pengguna

| Pengguna | Yang dilakukan |
|---|---|
| Pemilik | Semuanya: menghapus data, mengatur rak dan pengguna, mengubah catatan lama, mencadangkan data |
| Petugas | Mencatat keluar masuk dan bad stock, menambah dan mengubah barang dan supplier |

Hak akses diperiksa di C# (`Akun.cs`), bukan hanya tombolnya yang disembunyikan.

### Kebutuhan utama (Soal 1.3)

| No | Kebutuhan | Tabel | Form |
|---|---|---|---|
| 1 | Mengelola data barang dan pemasoknya | Barang, Supplier | List dan Entri Barang, Supplier |
| 2 | Mencatat barang masuk dan keluar | Mutasi | List dan Entri Mutasi |
| 3 | Memantau kapasitas gudang per rak | Rak, Barang | List dan Entri Rak, peta gudang |
| 4 | Memisahkan barang cacat dan memantau mutu kiriman supplier | Mutasi, Rak | List dan Entri Mutasi, peta gudang |
| 5 | Meramal stok habis dan menyusun daftar belanja | Mutasi, Barang, Supplier | Halaman Supplier |

## 2. Database

```mermaid
erDiagram
    SUPPLIER ||--o{ BARANG : memasok
    RAK ||--o{ BARANG : menyimpan
    BARANG ||--o{ MUTASI : bergerak
    PENGGUNA ||--o{ MUTASI : mencatat
```

- 1 supplier memasok banyak barang, 1 barang punya 1 supplier.
- 1 rak menyimpan banyak barang, 1 barang menempati 1 rak.
- 1 barang punya banyak mutasi, 1 mutasi mencatat 1 barang.
- 1 pengguna mencatat banyak mutasi, 1 mutasi dicatat 1 pengguna.

**Pengguna**

| Field | Tipe | Kunci | Keterangan |
|---|---|---|---|
| ID_Pengguna | INTEGER | PK | Nomor otomatis |
| Username | TEXT | | ID untuk masuk, tidak boleh kembar |
| Nama | TEXT | | |
| Sandi | TEXT | | Disimpan teracak, tidak bisa dibaca lagi |
| Peran | TEXT | | Pemilik atau Petugas |
| Status | TEXT | | Aktif atau Nonaktif |

**Supplier**

| Field | Tipe | Kunci | Keterangan |
|---|---|---|---|
| ID_Supplier | INTEGER | PK | Nomor otomatis |
| Nama | TEXT | | Wajib, tidak boleh kembar |
| Kontak | TEXT | | Telepon |
| Alamat | TEXT | | |

**Rak**

| Field | Tipe | Kunci | Keterangan |
|---|---|---|---|
| ID_Rak | INTEGER | PK | Nomor otomatis |
| Kode | TEXT | | Wajib, tidak boleh kembar, misalnya A1 |
| Nama | TEXT | | Misalnya "Rak semen" |
| Kapasitas | INTEGER | | Jumlah slot, minimal 1 |
| Jenis | TEXT | | Normal, atau Bad stock (hanya satu) |

**Barang**

| Field | Tipe | Kunci | Keterangan |
|---|---|---|---|
| ID_Barang | INTEGER | PK | Nomor otomatis |
| Kode | TEXT | | Tidak boleh kembar |
| Nama | TEXT | | Wajib, tidak boleh kembar |
| Satuan | TEXT | | sak, batang, kaleng |
| HargaBeli | REAL | | Untuk perkiraan biaya belanja |
| IsiPerSlot | REAL | | Berapa satuan yang muat di 1 slot |
| MinStok | REAL | | Batas perlu restok |
| Gambar | TEXT | | Nama file foto, boleh kosong |
| ID_Supplier | INTEGER | FK | Ke Supplier |
| ID_Rak | INTEGER | FK | Ke Rak |

**Mutasi**

| Field | Tipe | Kunci | Keterangan |
|---|---|---|---|
| ID_Mutasi | INTEGER | PK | Nomor otomatis |
| Tanggal | TEXT | | 2026-12-31 14:30, tidak boleh di masa depan |
| Jenis | TEXT | | Lima jenis, lihat di bawah |
| Jumlah | REAL | | Lebih dari 0 |
| Alasan | TEXT | | Lihat di bawah |
| Catatan | TEXT | | Boleh kosong |
| ID_Barang | INTEGER | FK | Ke Barang |
| ID_Pengguna | INTEGER | FK | Ke Pengguna (pencatat) |

| Jenis | Stok di rak | Bad stock | Alasan |
|---|---|---|---|
| Masuk | + | | Pembelian, Stok awal, Koreksi |
| Keluar | − | | Terjual, Dipakai sendiri, Hilang, Koreksi |
| Masuk cacat | | + | Cacat dari supplier |
| Pindah ke bad stock | − | + | Cacat dari supplier, Rusak di gudang |
| Keluar bad stock | | − | Retur ke supplier, Dimusnahkan, Koreksi |

**Stok tidak disimpan di tabel Barang.** Stok dihitung dari Mutasi, jadi catatan dan stok tidak mungkin berbeda. Mesin waktu juga jadi
mudah: cukup hitung mutasi sampai tanggal yang dipilih.

## 3. CRUD

| Tabel | Create | Read | Update | Delete |
|---|---|---|---|---|
| Pengguna | Tambah akun | Daftar, cari | Ubah, ganti sandi, nonaktifkan | Ditolak bila sudah pernah mencatat |
| Supplier | Tambah supplier | Daftar, cari, barang yang dipasok | Ubah | Ditolak bila masih memasok barang |
| Rak | Tambah rak | Daftar, cari, persen terisi | Ubah | Ditolak bila masih berisi barang, area bad stock tidak bisa dihapus |
| Barang | Tambah barang | Daftar, cari, peta gudang | Ubah | Ditolak bila sudah punya mutasi |
| Mutasi | Catat masuk atau keluar | Riwayat, cari, saring jenis | Ubah | Ditolak bila membuat stok minus atau rak lewat 100% |

Semua hapus hanya untuk pemilik.

### 10 form (Soal 2.2)

Setiap Form List punya tabel, kotak cari, dan tombol Tambah, Ubah, Hapus. Setiap Form Entri punya isian, tombol Simpan dan Batal.

| Tabel | Form List | Form Entri | Isian di Form Entri |
|---|---|---|---|
| Pengguna | FormPengguna | FormPenggunaEntri | ID masuk, nama, peran, status, sandi, ulangi sandi |
| Supplier | FormSupplier | FormSupplierEntri | Nama, kontak, alamat |
| Rak | FormRak | FormRakEntri | Kode, nama, kapasitas |
| Barang | FormBarang | FormBarangEntri | Kode, nama, satuan, harga beli, isi per slot, stok minimum, supplier, rak, foto |
| Mutasi | FormMutasi | FormMutasiEntri | Tanggal, jenis, barang, jumlah, alasan, catatan |

## 4. Flow

### Menu

```mermaid
flowchart TD
    A[Buka aplikasi] --> L[Login ID dan sandi]
    L --> V{Benar?}
    V -- Tidak --> L
    V -- Ya --> M[Menu utama]
    M --> G[Gudang]
    M --> K[Keluar Masuk]
    M --> S[Supplier]
    M --> U[Pengguna, khusus pemilik]
    U --> U1[List Pengguna] --> U2[Entri Pengguna]
    M --> C[Cadangkan, Pulihkan, Periksa data]
    G --> G1[Peta WizTree dan mesin waktu]
    G --> G2[List Barang] --> G3[Entri Barang]
    G --> G4[List Rak] --> G5[Entri Rak]
    K --> K1[List Mutasi] --> K2[Entri Mutasi]
    S --> S1[List Supplier] --> S2[Entri Supplier]
    S --> S3[Daftar belanja]
```

### Barang masuk dari supplier

```mermaid
flowchart TD
    A[Barang datang] --> B[Isi jumlah bagus dan jumlah cacat]
    B --> C{Rak dan area bad stock muat sampai 100%?}
    C -- Tidak --> D[Ditolak, tampilkan sisa yang muat] --> B
    C -- Ya --> E[Yang bagus masuk rak]
    C -- Ya --> F[Yang cacat masuk BAD STOCK]
    E --> G{Rak 90% atau lebih?}
    F --> G
    G -- Ya --> H[Peringatan]
    G -- Tidak --> I[Selesai]
```

### Bad stock

```mermaid
flowchart LR
    A[Cacat dari supplier] --> B[Area BAD STOCK]
    C[Rusak di gudang] --> B
    B --> D[Retur ke supplier]
    B --> E[Dimusnahkan]
    A --> F[Persen cacat supplier naik]
```

### Barang keluar

```mermaid
flowchart TD
    A[Klik Barang keluar] --> B[Pilih barang, isi jumlah dan alasan]
    B --> C{Stok cukup?}
    C -- Tidak --> D[Ditolak, tampilkan sisa stok] --> B
    C -- Ya --> E[Simpan ke Mutasi]
    E --> F[Stok turun, kotak di peta mengecil]
    F --> G{Stok di batas minimum?}
    G -- Ya --> H[Masuk daftar belanja]
    G -- Tidak --> I[Selesai]
```

### Belanja ke supplier

```mermaid
flowchart LR
    A[Mutasi keluar 30 hari] --> B[Ramalan habis] --> C[Daftar belanja per supplier] --> D[Barang datang] --> E[Catat barang masuk]
```

## 5. Fitur dan rumusnya

| Fitur | Cara kerja |
|---|---|
| Peta WizTree | Kelompok besar = rak, kotak di dalamnya = barang, luas kotak = slot yang dipakai, sisanya ruang kosong |
| Mesin waktu | Slider tanggal. Peta digambar dari mutasi sampai tanggal itu |
| Ramalan habis | Stok dibagi rata-rata keluar per hari |
| Daftar belanja | Barang di batas minimum atau habis dalam 14 hari, dikelompokkan per supplier |
| Bad stock | Kelompok merah bergaris di peta, kapasitasnya sendiri, juga dibatasi 100% |
| Mutu supplier | Persen cacat dari semua kiriman supplier itu |
| Barang mengendap | Tombol untuk menyorot barang yang tidak keluar lebih dari 30 hari |

- Stok = jumlah semua Masuk − jumlah semua Keluar
- Slot = Stok ÷ IsiPerSlot, dibulatkan ke atas
- Rak terisi = jumlah slot barang di rak itu ÷ Kapasitas, paling banyak 100%
- Persen cacat supplier = jumlah cacat dari supplier ÷ semua barang yang dikirimnya
- Rata-rata keluar per hari = Terjual dan Dipakai sendiri selama 30 hari terakhir ÷ 30
- Hari sampai habis = Stok ÷ Rata-rata keluar per hari
- Saran beli = yang terbesar antara (rata-rata × 30) dan (MinStok × 2), dikurangi Stok, paling kecil 0

**Contoh semen:** stok 60 sak, 20 sak per slot, keluar 90 sak dalam 30 hari, stok minimum 20.
Slot = 60 ÷ 20 = 3. Rata-rata = 90 ÷ 30 = 3 sak per hari. Habis dalam 60 ÷ 3 = 20 hari. Saran beli = 90 − 60 = 30 sak.

Barang yang belum pernah keluar tidak diramal dan ditulis "belum ada data".

## 6. Aturan validasi

- Stok tidak boleh minus, termasuk saat mutasi lama diubah atau dihapus.
- Jumlah lebih dari 0, kapasitas rak minimal 1, tanggal tidak di masa depan.
- Kode dan nama tidak boleh kembar.
- Isi rak lebih dari 100% ditolak, peringatan mulai 90%. Berlaku juga saat mengecilkan kapasitas rak atau mengubah isi per slot.
- Harus selalu ada minimal satu pemilik aktif. Lima kali salah sandi, tunggu 30 detik.
- Aturan dipasang di aplikasi (`Gudang.cs`) dan di SQLite sebagai trigger (`Aturan.cs`), seperti sekarang.

## 7. Sisa pekerjaan

| Tanggal | Pekerjaan |
|---|---|
| Sel 29 – Kam 31 Des | Coba di laptop Windows, perbaiki yang error |
| Jum 1 – Min 3 Jan | Isi laporan di template dosen: tabel, ER diagram, gambar 10 form |
| Sen 4 Jan | Kumpulkan |

## 8. Yang masih perlu ditanyakan

1. Ke dosen: apakah aplikasinya ikut dinilai, atau hanya laporan rancangan?
2. Ke kelompok: pembagian tugas, karena laporan meminta kontribusi tiap orang.

Versi sebelum perubahan ini tetap ada di GitHub: `587d753` (Kasir dan Gudang) dan `c1fbb91` (5 menu).
