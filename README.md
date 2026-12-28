# Sistem Toko Inventori — UTS Pemrograman Lanjut

Windows Forms .NET Framework 4.7.2, 1 database SQLite (`Toko.db`) dengan 5 tabel berelasi,
pola **Form List** + **Form Entri** untuk tiap tabel. Tanpa NuGet (DLL SQLite dibundle di `libs/`).

## Tabel
Pelanggan, Supplier, Item, Transaksi, Detail_Transaksi — skema sesuai laporan UTS
(lihat: Pelanggan.ID_Pelanggan → Transaksi.ID_Pelanggan; Supplier → Item;
Transaksi → Detail_Transaksi → Item).

## Form (10)
| Tabel | Form List | Form Entri |
|---|---|---|
| Pelanggan | `FormPelanggan` | `FormPelangganEntri` |
| Supplier | `FormSupplier` | `FormSupplierEntri` |
| Item | `FormItem` | `FormItemEntri` |
| Transaksi | `FormTransaksi` | `FormTransaksiEntri` |
| Detail_Transaksi | `FormDetailTransaksi` | `FormDetailEntri` |

Form list: cari (TextBox), Tambah/Ubah/Hapus, DataGridView, StatusStrip.
Form entri: Simpan/Batal, label ID ReadOnly.

## Cara buka
1. Extract zip
2. Double-click `SistemTokoInventori.sln`
3. Build → Rebuild Solution, F5

## Catatan
- `ConnectionManager.Get()` membuka `Toko.db` di folder aplikasi; kalau belum ada, dibuat
  otomatis beserta 5 tabel + data contoh.
- `PRAGMA foreign_keys=ON` diaktifkan agar FK ditegakkan.
- Hapus Pelanggan/Supplier/Item yang masih dipakai ditolak dengan pesan yang menyebut jumlah
  transaksi/barang terkait.

## Logika bisnis
- Subtotal = Qty × HargaSatuan − DiskonItem
- Total Transaksi = Σ Subtotal − Diskon (minimal 0); Kembalian = Bayar − Total
- Poin didapat = Total / 10.000 (hanya pelanggan terdaftar); poin dipakai mengurangi saldo poin pelanggan
- **Stok berkurang** saat barang masuk Detail_Transaksi, dan kembali saat detail diubah/dihapus
  atau nota dihapus. Barang tipe Jasa/NonInventori tidak memakai stok.
- Total, kembalian, dan poin nota dihitung ulang setiap detail ditambah, diubah, dipindah, atau dihapus
  (`ConnectionManager.HitungUlangTransaksi`). Semua perubahan berantai berjalan dalam satu transaksi database.
- Validasi: qty tidak boleh melebihi stok, bayar tidak boleh kurang dari total, poin dipakai tidak boleh
  melebihi saldo, kode barang unik (boleh kosong), angka tidak boleh negatif.

## Tampilan
- Ilustrasi toko bangunan digambar langsung dengan GDI+ (`Ilustrasi.cs`, tanpa file gambar): kuli memanggul sak semen
  di menu, gambar kecil per menu di header (tukang, truk pemasok, bata, nota, gerobak), gerobak kosong saat tabel kosong.
- Kode barang tampil sebagai label rak, nomor transaksi sebagai nomor nota (#0001), harga dalam Rupiah.
- Stok diberi tanda **Menipis** / **Habis** berdasarkan Min Stok; kembalian minus ditulis "kurang" berwarna merah.
- Menu utama menampilkan ringkasan data asli (jumlah data, barang perlu restok, nota kurang bayar).
- Form entri menghitung langsung: untung per satuan, stok tersisa, subtotal, total, kembalian, saldo poin.
- Kesalahan isian ditandai di sebelah kolomnya (ErrorProvider), bukan kotak pesan.
- Setelah simpan/hapus, baris yang baru disimpan langsung terpilih dan status bar memberi kabar singkat.

## Pintasan keyboard
| Tempat | Tombol |
|---|---|
| Menu utama | `1`–`5` membuka menu |
| Form list | `Ctrl+N` tambah · `Enter`/`F2`/klik dua kali ubah · `Del` hapus · `Ctrl+F` cari · `Esc` hapus pencarian / tutup · klik kanan untuk menu |
| Form entri | `Enter` simpan · `Esc` batal |
