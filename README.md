# TB. Luwes: Sistem Inventori Gudang (UTS Pemrograman Lanjut)

Aplikasi gudang toko bangunan dengan C# Windows Forms (.NET Framework 4.7.2) dan SQLite. Setiap layar adalah form WinForms
yang ditimpa halaman web lewat WebView2. Semua DLL sudah ada di `libs/`, jadi tidak perlu NuGet.

- [PENJELASAN.md](PENJELASAN.md): cara kerja kodenya
- [RENCANA.md](RENCANA.md): tabel, CRUD, flow, dan rumus

## Cara membuka
1. Buka `SistemTokoInventori.sln` di Visual Studio, lalu tekan F5.
2. `Toko.db` beserta data contoh dibuat otomatis di `bin\Debug`. Masuk dengan salah satu akun contoh:

| ID | Sandi | Peran |
|---|---|---|
| pemilik | pemilik123 | Pemilik |
| gudang1 | gudang123 | Petugas |
| gudang2 | gudang123 | Petugas |

Build dan Rebuild tidak menghapus data. Untuk kembali ke data contoh, tutup aplikasi lalu hapus `bin\Debug\Toko.db`.
`Toko.db` dari versi Kasir tidak dihapus, tetapi diganti namanya menjadi `Toko-versi-kasir-....db`.

## Menu
| Menu | Isi |
|---|---|
| Gudang | Peta isi gudang per rak, area bad stock, mesin waktu, barang mengendap, data barang, data rak |
| Keluar Masuk | Mencatat barang masuk, keluar, dan bad stock, beserta riwayatnya |
| Supplier | Data supplier, daftar belanja, persen barang cacat |
| Pengguna | Akun dan hak akses (hanya pemilik) |

Isi tiap rak paling banyak 100%. Peringatan muncul mulai 90%.

## Tips
- Klik judul rak di peta untuk memperbesarnya. Kembali dengan **← Semua** atau `Esc`.
- Pilih tanggal di samping slider untuk langsung melihat isi gudang hari itu.
- **Daftar belanja** di layar Supplier menggabungkan semua supplier beserta total biayanya.

## Pintasan
`1` sampai `4` membuka menu, `/` mencari, `Esc` menutup. Di form entri: `Enter` simpan, `Esc` batal.

## Kalau WebView2 tidak ada
WebView2 Runtime biasanya sudah terpasang di Windows 10 dan 11. Tanpa itu semua layar tampil sebagai Form List WinForms, dan
semua data tetap bisa dikelola. Yang hilang hanya peta, mesin waktu, dan daftar belanja.

Versi lama ada di commit `587d753` (Kasir dan Gudang) dan `c1fbb91` (5 menu).
