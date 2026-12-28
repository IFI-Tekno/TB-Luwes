# Penjelasan kode

## 1. Gambaran besar

Kode dibagi berlapis. Tiap lapis hanya berbicara dengan lapis di bawahnya.

```
Halaman web (Web/*.html, *.js)   yang dilihat dan diklik pengguna
        │  TB.panggil('bayar', {...})
JembatanWeb.cs                   menerima pesan dari web, memanggil C#, mengirim jawaban
        │
Toko.cs                          semua aturan toko: bayar, barang masuk, hapus
        │
Db.cs                            menjalankan SQL
        │
Toko.db                          database SQLite
```

Form WinForms memakai `Toko.cs` dan `Db.cs` yang sama, jadi aturannya tidak ditulis dua kali.

## 2. Contoh lengkap: apa yang terjadi saat tombol Bayar ditekan

1. `kasir.js`, fungsi `bayar()`: mengirim id pelanggan, diskon, poin, uang bayar, dan isi keranjang (id barang dan jumlah).
2. `JembatanWeb.cs`, `case "bayar"`: mengubah pesan itu menjadi nilai C#, lalu memanggil `Toko.Bayar`.
3. `Toko.cs`, `Bayar()`:
   - mengambil harga dari database, memeriksa stok, lalu mengurangi stok;
   - menghitung total, kembalian, dan poin;
   - menyimpan `Transaksi`, `Detail_Transaksi`, dan saldo poin pelanggan.
4. Semua langkah nomor 3 berada dalam satu **transaksi database** (`db.Transaksi`). Kalau satu langkah gagal, semuanya dibatalkan,
   jadi tidak mungkin stok berkurang tanpa ada notanya.
5. Nota yang baru dikirim balik ke `kasir.js`, lalu layar "Lunas" muncul.

Barang masuk mengikuti jalur yang sama: `masuk.js` → `case "simpanBarangMasuk"` → `Toko.BarangMasuk`.

## 3. Isi tiap file

| File | Tugas |
|---|---|
| `Program.cs` | Titik mulai, dan `Layar.Buat` yang membuat form dari namanya |
| `ConnectionManager.cs` | Membuka koneksi, membuat tabel dan view |
| `DataContoh.cs` | Data awal |
| `Cadangan.cs` | Mencadangkan dan memulihkan database |
| `Aturan.cs` | Validasi di database: daftar aturan yang dijadikan trigger SQLite |
| `Galat.cs` | Mengubah galat teknis menjadi kalimat yang dimengerti pengguna |
| `Db.cs` | `Jalankan`, `Angka`, `Daftar`, `Satu`, `Simpan`, `Transaksi` |
| `Toko.cs` | Aturan toko |
| `JembatanWeb.cs` | Daftar aksi yang bisa diminta halaman web |
| `LapisanWeb.cs` | Memasang WebView2 menutupi form |
| `FormList.cs` | Induk untuk form daftar: cari, tabel, tambah, ubah, hapus |
| `FormEntri.cs` | Induk untuk form isian: memuat, memeriksa, menyimpan |
| `FormKasir`, `FormGudang`, `FormPelanggan`, `FormSupplier` | Turunan `FormList`: hanya query dan cara menghapus |
| `FormItemEntri`, `FormPelangganEntri`, `FormSupplierEntri` | Turunan `FormEntri`: hanya susunan isian dan pemeriksaannya |
| `GambarBarang.cs` | Menentukan kategori dan gambar barang |
| `Ui.cs` | Warna, huruf, format rupiah |
| `Web/app.js` | Fungsi bersama: `TB.panggil`, format rupiah, pesan, dialog |
| `Web/kasir.js`, `Web/struk.js` | Layar Kasir dan struk |
| `Web/gudang.js`, `Web/masuk.js` | Layar Gudang dan barang masuk |
| `Web/daftar.js` | Pola bersama Pelanggan dan Supplier |

## 4. Rumus

- Subtotal = Qty × Harga
- Total = jumlah subtotal − diskon − poin × Rp 100, paling kecil 0
- Kembalian = Bayar − Total
- Poin didapat = Total ÷ Rp 10.000, dibulatkan ke bawah, hanya untuk pelanggan terdaftar
- Slot = Stok ÷ Isi per slot, dibulatkan ke atas. Contoh: 50 sak semen, 20 sak per slot, berarti 3 slot
- Perlu restok = stok sudah sama dengan atau di bawah stok minimum

## 5. Database

```mermaid
erDiagram
    Pelanggan |o--o{ Transaksi : "belanja"
    Transaksi ||--|{ Detail_Transaksi : "berisi"
    Item ||--o{ Detail_Transaksi : "terjual"
    Supplier |o--o{ Item : "memasok"
    Supplier ||--o{ Pembelian : "mengirim"
    Pembelian ||--|{ Detail_Pembelian : "berisi"
    Item ||--o{ Detail_Pembelian : "dibeli"
```

- `Transaksi` dan `Detail_Transaksi` mencatat penjualan, stok berkurang.
- `Pembelian` dan `Detail_Pembelian` mencatat barang masuk, stok bertambah.
- `Pengaturan` menyimpan kapasitas gudang.
- `v_Barang` dan `v_Nota` adalah **view**, yaitu query yang disimpan dengan nama. Jumlah slot dihitung di `v_Barang`.

## 6. Validasi

Data diperiksa di tiga lapis. Kalau satu lapis terlewat, lapis berikutnya tetap menolak.

| Lapis | Tempat | Contoh |
|---|---|---|
| Halaman | `kasir.js`, `masuk.js` | Bertanya dulu bila isian janggal; `1.000` dibaca seribu; tombol Bayar tidak bisa terpicu dua kali |
| Aplikasi | `Toko.cs`, form entri | Stok cukup, uang bayar cukup, diskon tidak melebihi belanja |
| Database | `Aturan.cs` | Stok tidak minus, kode tidak kembar, kembalian = bayar - total |

**Aturan database.** Tiap baris di `Aturan.cs` berisi tabel, kolom, syarat, dan pesan. `Pasang()` mengubahnya menjadi *trigger*, yaitu
perintah yang dijalankan SQLite sendiri sebelum data disimpan. Jadi walaupun `Toko.db` diubah lewat DB Browser, data yang keliru tetap
ditolak. Daftar yang sama dipakai tombol **Periksa data** di menu untuk mencari data yang sudah terlanjur keliru.

**Antisipasi tindakan pengguna**

| Yang mungkin dilakukan | Yang terjadi |
|---|---|
| Uang bayar kelebihan nol (kembalian Rp 100.000 atau lebih) | Ditanya "Sudah benar?" |
| Diskon lebih dari setengah belanja | Ditanya dulu |
| Harga beli di atas harga jual, atau jauh berbeda dari sebelumnya | Ditanya dulu |
| Barang masuk melebihi kapasitas gudang | Ditanya dulu |
| Menekan Bayar atau Simpan berkali-kali | Hanya tersimpan sekali |
| Menutup layar saat keranjang atau form masih terisi | Ditanya dulu |
| Membuka aplikasi dua kali | Yang kedua ditolak |
| `Toko.db` rusak | File disimpan dengan nama lain, aplikasi tetap bisa dibuka |

## 7. Pertanyaan yang mungkin muncul

**Kenapa ada kelas induk `FormList` dan `FormEntri`?**
Semua daftar punya cari, tabel, tambah, ubah, hapus. Daripada ditulis empat kali, ditulis sekali di kelas induk. Kelas turunan
hanya mengisi bagian yang berbeda (pewarisan).

**Bagaimana mencegah SQL injection?**
Nilai dari pengguna tidak pernah disambung ke teks SQL. Nilainya dikirim sebagai parameter `@p0`, `@p1`, dan seterusnya di `Db.cs`.

**Bagaimana kalau nama barang diisi kode HTML atau JavaScript (XSS)?**
Semua teks dilewatkan `TB.esc()` di `app.js` sebelum ditampilkan, jadi muncul sebagai tulisan biasa dan tidak dijalankan.

**Kenapa memakai trigger, bukan CHECK di CREATE TABLE?**
SQLite tidak bisa menambah CHECK ke tabel yang sudah ada tanpa membuat ulang tabelnya. Trigger bisa dipasang ke database lama tanpa
menyentuh isinya, dan pesannya bisa ditulis sendiri.

**Kenapa harga tidak dikirim dari halaman kasir?**
Supaya harga yang dipakai selalu yang ada di database. Halaman web hanya mengirim barang mana dan berapa.

**Bagaimana peta gudang digambar?**
Fungsi `bagi()` di `gudang.js`. Daftar barang dibelah dua dengan jumlah slot yang hampir sama, bidangnya dibelah dengan perbandingan
yang sama, lalu tiap belahan dibagi lagi dengan fungsi yang sama (rekursif) sampai tersisa satu barang. Hasilnya, luas kotak sebanding slot.

**Bagaimana cara kerja cadangan data?**
`Cadangan.cs` memakai `BackupDatabase`, fitur bawaan SQLite yang aman walau database sedang dibuka. Saat memulihkan, urutannya:
periksa dulu filenya (`PRAGMA integrity_check` dan nama tabelnya), simpan data sekarang sebagai pengaman, baru ditimpa. Kalau
filenya rusak, data tidak diubah.

**Kenapa struk bisa jadi PDF?**
Struk adalah halaman web yang dicetak dengan `window.print()`. Jendela cetaknya menyediakan pilihan simpan sebagai PDF.

**Apa yang terjadi kalau nota atau pembelian dihapus?**
`HapusNota` mengembalikan stok dan poin. `HapusBarangMasuk` mengurangi stok lagi, dan ditolak bila barangnya sudah terjual. Harga beli
tidak kembali ke harga lama.
