# Penjelasan kode

## 1. Gambaran besar

Kode dibagi berlapis. Tiap lapis hanya berbicara dengan lapis di bawahnya.

```
Halaman web (Web/*.html, *.js)   yang dilihat dan diklik pengguna
        │  TB.panggil('catat', {...})
JembatanWeb.cs                   menerima pesan dari web, memanggil C#, mengirim jawaban
        │
Gudang.cs, Akun.cs               aturan gudang, login, dan hak akses
        │
Db.cs                            menjalankan SQL
        │
Toko.db                          SQLite, dengan trigger dari Aturan.cs
```

Form WinForms memakai `Gudang.cs` dan `Db.cs` yang sama, jadi aturannya tidak ditulis dua kali.

## 2. Ide utamanya: stok tidak disimpan

Tabel `Barang` tidak punya kolom stok. Stok dihitung dari semua catatan di tabel `Mutasi`:

| Jenis | Stok di rak | Bad stock |
|---|---|---|
| Masuk | + | |
| Keluar | − | |
| Masuk cacat | | + |
| Pindah ke bad stock | − | + |
| Keluar bad stock | | − |

View `v_Mutasi` mengubah tabel ini menjadi kolom `baik` dan `cacat` (plus atau minus), lalu `v_Barang` menjumlahkannya. Untungnya:

- stok dan riwayatnya tidak mungkin berbeda;
- menghapus atau mengubah catatan tidak perlu kode tambahan untuk mengembalikan stok;
- mesin waktu cukup menjumlahkan catatan sampai tanggal yang dipilih.

## 3. Contoh lengkap: 100 sak semen datang, 5 cacat

1. `catat.js`: pengguna mengisi 95 bagus dan 5 cacat. `tampilPratinjau()` langsung menunjukkan rak akan terisi berapa persen.
2. Tombol Simpan mengirim dua baris: `Masuk` 95 dan `Masuk cacat` 5.
3. `JembatanWeb.cs`, `case "catat"`: mengubah pesan menjadi nilai C#, lalu memanggil `Gudang.Catat`.
4. `Gudang.cs`, `Periksa()`: rak semen dan area bad stock harus muat. Kalau lewat 100%, ditolak beserta sisa yang masih muat.
5. Kedua baris disimpan dalam satu **transaksi database**: berhasil semua, atau batal semua.
6. Jawabannya daftar rak yang sudah 90% atau lebih, ditampilkan sebagai peringatan. Peta digambar ulang.

## 4. Isi tiap file

| File | Tugas |
|---|---|
| `Program.cs` | Titik mulai. `Layar.Buat` membuat form dari namanya dan memeriksa hak akses |
| `Akun.cs` | Login, hak akses, mengacak sandi |
| `Gudang.cs` | Aturan gudang: mencatat, batas 100%, peringatan 90%, hapus |
| `Aturan.cs` | Validasi di database: daftar aturan yang dijadikan trigger SQLite |
| `ConnectionManager.cs` | Membuka koneksi, membuat tabel dan view |
| `DataContoh.cs` | Data awal |
| `Db.cs` | `Jalankan`, `Angka`, `Daftar`, `Satu`, `Simpan`, `Transaksi` |
| `Galat.cs` | Mengubah galat teknis menjadi kalimat yang dimengerti |
| `Cadangan.cs` | Mencadangkan dan memulihkan database |
| `JembatanWeb.cs`, `LapisanWeb.cs` | Pesan antara web dan C#, dan memasang WebView2 menutupi form |
| `FormLogin`, `FormMenu` | Layar masuk dan menu utama |
| `FormList.cs` | Induk semua Form List: cari, tabel, tambah, ubah, hapus |
| `FormEntri.cs` | Induk semua Form Entri: memuat, memeriksa, menyimpan |
| `FormBarang`, `FormRak`, `FormMutasi`, `FormSupplier`, `FormPengguna` | Form List tiap tabel: hanya query dan cara menghapus |
| `Form...Entri` | Form Entri tiap tabel: hanya susunan isian dan pemeriksaannya |
| `FormGudang` | Rangka layar peta |
| `Web/gudang.js` | Peta, mesin waktu, denah |
| `Web/catat.js` | Laci untuk mencatat, dipakai di Gudang dan Keluar Masuk |
| `Web/daftar.js` | Pola bersama halaman Barang, Rak, Supplier, Pengguna |

## 5. CRUD

| | Di mana |
|---|---|
| Create, Update | `Db.Simpan`, dipanggil `FormEntri.Simpan` dan `Gudang.Catat` |
| Read | `Query` di tiap Form List, dan `JembatanWeb.cs` untuk halaman web |
| Delete | `Gudang.Hapus...`, hanya pemilik, ditolak bila datanya masih dipakai |

## 6. Rumus

- Slot = Stok ÷ Isi per slot, dibulatkan ke atas. Contoh: 50 sak, 20 sak per slot, berarti 3 slot
- Rak terisi = jumlah slot ÷ kapasitas
- Habis dalam = Stok ÷ (keluar 30 hari terakhir ÷ 30)
- Saran beli = terbesar antara keluar 30 hari dan 2 × stok minimum, dikurangi stok. Muncul bila stok di batas minimum atau habis dalam 14 hari
- Persen cacat supplier = jumlah cacat dari supplier ÷ semua barang yang dikirimnya

## 7. Validasi

| Lapis | Contoh |
|---|---|
| Halaman (`catat.js`) | Tombol Simpan terkunci bila lewat 100%; `1.000` dibaca seribu; klik dua kali hanya tersimpan sekali |
| Aplikasi (`Gudang.cs`, form entri) | Stok cukup, rak muat, sandi minimal 8 huruf |
| Database (`Aturan.cs`) | Aturan yang sama sebagai trigger, jadi berlaku walau diubah lewat DB Browser |

`Aturan.cs` punya dua daftar. `Daftar` memeriksa satu baris **sebelum** disimpan (nama tidak kosong, jumlah lebih dari 0).
`Keadaan` memeriksa seluruh gudang **sesudah** berubah (tidak ada rak lewat 100%, stok tidak minus di tanggal mana pun, selalu ada
pemilik aktif). Kalau dilanggar, perubahannya dibatalkan. Tombol **Periksa data** memakai dua daftar yang sama.

**Tindakan pengguna yang sudah diantisipasi**

| Yang dilakukan | Yang terjadi |
|---|---|
| Memakai Windows berbahasa Indonesia, Arab, atau Thailand | Tanggal tetap disimpan dalam satu bentuk (`Ui.Waktu`) |
| Jam laptop mundur | Pencatatan dicegah dan dijelaskan, supaya urutan catatan tidak kacau |
| Menambah barang "Semen  50kg" dengan spasi ganda atau karakter tak kasat mata | Dianggap kembar dan ditolak (`FormEntri.Rapikan`) |
| Mengetik `1e3`, `-5`, `5 sak`, atau `1,500` di jumlah | Ditolak. `1.000` dibaca seribu, `1,5` dibaca satu setengah (`TB.baca`) |
| Klik ganda di menu | Hanya satu jendela yang terbuka |
| Memutar roda mouse di atas pilihan | Pilihannya tidak ikut berganti |
| Mengganti satuan sak menjadi kg | Ditanya dulu, karena angka lama tidak ikut berubah |
| Mencatat sambil melihat masa lalu | Peta dikembalikan ke sekarang dulu |
| Memulihkan cadangan yang tidak punya pemilik aktif | Ditolak, supaya tidak ada yang terkunci di luar |
| Menghapus atau mengunci `Toko.db` saat aplikasi terbuka | Diberi tahu dengan kalimat yang jelas |

## 8. Pertanyaan yang mungkin muncul

**Bagaimana sandi disimpan?**
Tidak disimpan apa adanya. `Akun.Acak` mencampurnya dengan angka acak (garam) lalu mengacaknya 100.000 kali dengan PBKDF2. Hasilnya tidak
bisa dibalik. Saat login, sandi yang diketik diacak dengan cara yang sama lalu dibandingkan.

**Apakah petugas bisa menghapus lewat jalan lain?**
Tidak. Tombolnya memang disembunyikan di halaman, tetapi yang menentukan adalah `Akun.HanyaPemilik()` di C#. Kecuali orang itu membuka
file `Toko.db` langsung, karena SQLite tidak punya sistem pengguna.

**Bagaimana peta digambar?**
Fungsi `bagi()` di `gudang.js`. Daftar dibelah dua dengan luas yang hampir sama, bidangnya dibelah dengan perbandingan yang sama, lalu tiap
belahan dibagi lagi dengan fungsi yang sama (rekursif) sampai tersisa satu kotak.

**Bagaimana mesin waktu bekerja?**
Semua catatan dikirim sekali ke halaman. Saat slider digeser, `keadaan()` menjumlahkan catatan sampai tanggal itu, lalu peta digambar ulang.
Kotak yang sudah ada dipakai lagi, sehingga terlihat membesar dan mengecil.

**Bagaimana satu kelompok diperbesar?**
`perbesar()` menyimpan kunci kelompoknya di `zoom`. Lalu `gambarPeta()` hanya memberikan kelompok itu ke `bagi()`, jadi seluruh kanvas
dipakai untuk satu rak atau kategori saja.

**Kenapa ada kelas induk `FormList` dan `FormEntri`?**
Lima tabel punya pola yang sama. Ditulis sekali di kelas induk, turunannya hanya mengisi bagian yang berbeda (pewarisan).

**Bagaimana mencegah SQL injection dan XSS?**
Nilai dari pengguna dikirim sebagai parameter `@p0`, `@p1`, tidak disambung ke teks SQL. Di halaman, semua teks dilewatkan `TB.esc()`.

**Kenapa memakai trigger, bukan CHECK?**
CHECK hanya bisa melihat satu baris, sedangkan batas 100% perlu menjumlahkan banyak baris.
