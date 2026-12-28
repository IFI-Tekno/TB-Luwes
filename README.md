# TB. Luwes: Sistem Toko Inventori (UTS Pemrograman Lanjut)

Aplikasi toko bangunan dengan C# Windows Forms (.NET Framework 4.7.2) dan SQLite. Setiap layar utama adalah form
WinForms yang ditimpa halaman web lewat WebView2. Semua DLL sudah ada di `libs/`, jadi tidak perlu NuGet.

Penjelasan isi kode ada di [PENJELASAN.md](PENJELASAN.md).

## Cara membuka
1. Buka `SistemTokoInventori.sln` di Visual Studio.
2. Tekan F5. `Toko.db` beserta data contoh dibuat otomatis di `bin\Debug`.

Build dan Rebuild tidak menghapus data. Untuk kembali ke data contoh, tutup aplikasi lalu hapus `bin\Debug\Toko.db`.
`Toko.db` di folder proyek hanya contoh isi untuk dilihat di DB Browser.

## Menu
| Menu | Isi |
|---|---|
| Kasir | Kartu barang bergambar, keranjang, diskon, poin, bayar, cetak struk 80 mm atau PDF, riwayat nota |
| Gudang | Peta isi gudang per slot rak, denah rak, data barang, barang masuk dari supplier |
| Pelanggan | Data pelanggan, saldo poin, riwayat belanja |
| Supplier | Data supplier, barang yang dipasok, riwayat barang masuk |

## Cadangan data
Tombol **Cadangkan data** di menu utama menyimpan seluruh database ke satu file `.db`. **Pulihkan data** menggantinya kembali
dengan isi file itu; data sebelum dipulihkan otomatis disimpan di `bin\Debug\cadangan`. Foto barang tidak ikut dicadangkan.

## Periksa data
Tombol **Periksa data** di menu utama memeriksa seluruh isi database: file rusak, data yang menyalahi aturan, dan total nota yang
tidak cocok. Aturannya juga dipasang di `Toko.db` sebagai trigger, jadi berlaku walau diubah lewat DB Browser.

## Pintasan
| Tempat | Tombol |
|---|---|
| Menu | `1` sampai `4` membuka menu |
| Semua layar | `/` cari, `Esc` menutup |
| Kasir | `Enter` di kotak cari menambah barang teratas, `F9` bayar, `F2` riwayat, `P` cetak struk setelah lunas |
| Form entri | `Enter` simpan, `Esc` batal |

## Kalau WebView2 tidak ada
WebView2 Runtime biasanya sudah terpasang di Windows 10 dan 11. Tanpa itu layar tampil sebagai Form List WinForms:
data barang, pelanggan, dan supplier tetap bisa dikelola, tetapi transaksi kasir dan barang masuk memerlukan WebView2.

Versi sebelumnya (5 menu, seluruhnya Form List dan Form Entri) ada di commit `c1fbb91`.
