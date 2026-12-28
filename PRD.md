# PRD TB. Luwes: Sistem Inventori Gudang

UTS Pemrograman Lanjut (ST122). Kondisi per 28 Desember 2026. Semua fitur di bawah sudah dibuat dan lolos uji otomatis, tetapi
belum diuji di Windows.

## 1. Masalah dan tujuan

Toko bangunan menyimpan barang yang besar dan beragam. Tanpa pencatatan yang rapi, pemilik sulit tahu gudang tinggal muat berapa,
barang apa yang hampir habis, dan barang cacat mana yang harus diretur.

| Tujuan | Ukuran berhasil |
|---|---|
| Isi gudang terlihat sekali pandang | Persen tiap rak tampil di satu layar |
| Stok selalu cocok dengan catatannya | Stok dihitung dari catatan, tidak diketik terpisah |
| Rak tidak kelebihan isi | Tidak ada rak yang bisa lewat 100% |
| Tidak terlambat belanja | Barang yang habis dalam 14 hari masuk daftar belanja |
| Barang cacat tidak tercampur | Barang cacat punya area dan hitungan sendiri |

## 2. Pengguna

| Pengguna | Kebutuhan | Hak akses |
|---|---|---|
| Pemilik | Memantau kapasitas, belanja, mutu supplier | Semuanya |
| Petugas gudang | Mencatat barang masuk, keluar, dan cacat dengan cepat | Mencatat, serta menambah dan mengubah barang dan supplier. Tidak bisa menghapus, mengatur rak, mengubah catatan lama, atau mencadangkan data |

## 3. Fitur

| No | Fitur | Dianggap selesai bila |
|---|---|---|
| F1 | Login | ID dan sandi salah ditolak. Lima kali salah, tunggu 30 detik. Sandi disimpan teracak |
| F2 | Peta gudang ala WizTree | Luas kotak sebanding dengan slot. Bisa per rak, kategori, supplier, atau denah slot. Klik judul memperbesar kelompok |
| F3 | Mesin waktu | Slider, tombol putar, atau kalender menampilkan isi gudang pada tanggal itu |
| F4 | Keluar masuk | Stok berubah otomatis dari catatan. Keluar melebihi stok ditolak |
| F5 | Batas kapasitas | Peringatan mulai 90%. Lewat 100% ditolak, beserta sisa yang masih muat |
| F6 | BAD STOCK | Barang datang dipisah menjadi bagus dan cacat. Yang cacat bisa diretur atau dimusnahkan |
| F7 | Ramalan habis | Menampilkan perkiraan hari sampai habis dari rata-rata 30 hari |
| F8 | Daftar belanja | Dikelompokkan per supplier dengan total biaya. Pesanan bisa disalin |
| F9 | Mutu supplier | Persen barang cacat dari semua kiriman supplier itu |
| F10 | Barang mengendap | Menyorot barang yang lebih dari 30 hari tidak keluar |
| F11 | Data barang, rak, supplier | Tambah, ubah, hapus, cari. Hapus ditolak bila masih dipakai |
| F12 | Cadangkan, pulihkan, periksa data | File cadangan yang rusak ditolak tanpa mengubah data sekarang |

**Tidak termasuk:** kasir, struk, poin pelanggan, pemakaian lewat jaringan, dan mengatur akun dari menu.

## 4. Data

| Tabel | Isi | Relasi |
|---|---|---|
| Supplier | Nama, kontak, alamat | 1 supplier memasok banyak barang |
| Rak | Kode, nama, kapasitas, jenis (Normal atau Bad stock) | 1 rak menyimpan banyak barang |
| Barang | Kode, nama, satuan, harga beli, isi per slot, stok minimum, gambar | Punya 1 supplier dan 1 rak |
| Mutasi | Tanggal, jenis, jumlah, alasan, catatan | Milik 1 barang, dicatat 1 pengguna |
| Pengguna | ID, nama, sandi, peran, status | 1 pengguna mencatat banyak mutasi |

ER diagram lengkap: `diagram/01_erd.png`.

## 5. Flow

Gambar semua flow: `diagram/02_flow.png`.

1. **Menu:** login, lalu pilih Gudang, Keluar Masuk, atau Supplier.
2. **Barang datang:** isi jumlah bagus dan cacat, sistem memeriksa kapasitas, lalu yang bagus masuk rak dan yang cacat masuk BAD STOCK.
3. **Barang keluar:** isi jumlah, sistem memeriksa stok, lalu barang yang menipis masuk daftar belanja.
4. **Bad stock:** dari supplier atau rusak di gudang, lalu diretur atau dimusnahkan.
5. **Belanja:** ramalan habis menghasilkan daftar belanja, pesanan disalin ke supplier, lalu barang datang dicatat.

## 6. Rumus

- Slot = Stok ÷ Isi per slot, dibulatkan ke atas
- Rak terisi = jumlah slot barang ÷ kapasitas rak
- Habis dalam = Stok ÷ (yang terjual atau dipakai 30 hari terakhir ÷ 30)
- Saran beli = yang terbesar antara keluar 30 hari dan 2 × stok minimum, dikurangi stok
- Persen cacat supplier = jumlah cacat dari supplier ÷ semua barang yang dikirimnya

## 7. Kebutuhan teknis

- Aplikasi desktop: C# Windows Forms, .NET Framework 4.7.2, database SQLite dalam satu file, tanpa internet.
- Tampilan utama memakai WebView2. Tanpa WebView2, semua layar tampil sebagai form WinForms biasa.
- Aturan data dipasang di aplikasi dan sebagai trigger SQLite, jadi berlaku juga bila file database diubah lewat DB Browser.

## 8. Yang belum pasti

1. Hasil uji di laptop Windows.
2. Apakah dosen menilai aplikasinya, atau hanya laporan rancangannya.
