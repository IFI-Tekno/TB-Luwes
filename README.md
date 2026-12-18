# TB. Luwes — Aplikasi Toko Bangunan (WinForms, .NET Framework 4.7.2)

Tugas PL: Windows Forms dengan **3 database** (SQLite), logika sederhana, UI code-only.

## Isi
- `TB_Luwes.sln` / `TBLuwes/TBLuwes.csproj`
- Form: `FormMenu` (4 tombol), `FormBarang`, `FormSupplier`, `FormKasir`, `FormLaporan`
- `ConnectionManager.cs` — 3 koneksi SQLite + auto-create tabel/data contoh
- `Ui.cs` — poles tampilan (header, tombol flat, tabel)
- `libs/` — System.Data.SQLite.dll + SQLite.Interop.dll (x86 & x64) — **tidak perlu NuGet**
- `DB_Barang.db`, `DB_Supplier.db`, `DB_Transaksi.db` — sudah terisi data contoh
- `diagram/` — arsitektur, flowchart, mockup UI

## Cara buka
1. Extract zip
2. Double-click **TB_Luwes.sln** (Visual Studio 2019/2022, workload ".NET desktop development")
3. **Build → Rebuild Solution** (F5 untuk run)

Tidak ada NuGet package yang perlu diinstall — DLL SQLite sudah ada di `libs/` dan
sudah direferensikan di `.csproj`. Interop DLL otomatis dicopy ke bin\Debug\x86 & x64.

## Database (3 file, tanpa FK antar file)
| File | Tabel | Kolom |
|---|---|---|
| DB_Barang.db | Barang | id, nama, satuan, harga, stok |
| DB_Supplier.db | Supplier | id, nama, telepon |
| DB_Transaksi.db | Transaksi | id, tanggal, nama_barang, qty, total |

Kalau file `.db` hilang, aplikasi membuatnya otomatis + data contoh saat pertama dibuka.

## Alur presentasi (3 kalimat)
1. Barang & Supplier: CRUD di form masing-masing (tambah/update/hapus).
2. Kasir: pilih barang → isi qty → stok dicek → transaksi dicatat (DB_Transaksi) + stok berkurang (DB_Barang).
3. Laporan: membaca DB_Transaksi, menampilkan semua transaksi + total omzet.

## Catatan
- Semua form dibuat **code-only** (tanpa Designer/.resx) supaya tidak ada error desain.
- `ConnectionManager.GetBarang()` dkk membuka koneksi; form menutupnya di event `FormClosed`.
