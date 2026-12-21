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
- Hapus Supplier/Item yang masih dipakai akan ditolak dengan pesan (FK constraint).
