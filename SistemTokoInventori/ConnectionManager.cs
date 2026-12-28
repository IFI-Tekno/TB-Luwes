using System;
using System.Data.SQLite;
using System.IO;

namespace SistemTokoInventori
{
    // Membuka koneksi ke Toko.db dan menyiapkan isinya (tabel, view, data contoh)
    public static class ConnectionManager
    {
        public static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string FileDb = Path.Combine(Folder, "Toko.db");

        public static SQLiteConnection Get() { return Buka(FileDb); }

        public static SQLiteConnection Buka(string file)
        {
            var conn = new SQLiteConnection("Data Source=" + file + ";foreign keys=true");
            conn.Open();
            return conn;
        }

        // Dipanggil sekali saat aplikasi dibuka (Program.cs)
        public static void Siapkan()
        {
            bool baru = !File.Exists(FileDb) || new FileInfo(FileDb).Length == 0;
            using (var db = new Db())
                db.Transaksi(() =>   // kalau terputus di tengah, tidak ada database setengah jadi
                {
                    Aturan.Lepas(db);
                    db.Jalankan(Tabel);
                    if (baru) db.Jalankan(DataContoh.Sql);

                    // Database versi lama belum punya dua kolom ini
                    TambahKolom(db, "Item", "IsiPerSlot", "REAL DEFAULT 0");
                    TambahKolom(db, "Item", "Gambar", "TEXT");
                    db.Jalankan(View);
                    Aturan.Pasang(db);
                });
        }

        // Toko.db yang rusak tidak dihapus, hanya diganti namanya, lalu dibuat yang baru
        public static void MulaiBaru()
        {
            File.Move(FileDb, Path.Combine(Folder, "Toko-rusak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".db"));
            Siapkan();
        }

        private static void TambahKolom(Db db, string tabel, string kolom, string tipe)
        {
            if (db.Angka("SELECT COUNT(*) FROM pragma_table_info(@p0) WHERE name=@p1", tabel, kolom) == 0)
                db.Jalankan("ALTER TABLE " + tabel + " ADD COLUMN " + kolom + " " + tipe);
        }

        private const string Tabel = @"
CREATE TABLE IF NOT EXISTS Pelanggan (
    ID_Pelanggan INTEGER PRIMARY KEY AUTOINCREMENT,
    Nama TEXT, Telepon TEXT, Alamat TEXT, Poin INTEGER DEFAULT 0);

CREATE TABLE IF NOT EXISTS Supplier (
    ID_Supplier INTEGER PRIMARY KEY AUTOINCREMENT,
    Nama_Supplier TEXT NOT NULL, Kontak TEXT, Alamat TEXT);

CREATE TABLE IF NOT EXISTS Item (
    ID_Item INTEGER PRIMARY KEY AUTOINCREMENT,
    Kode TEXT UNIQUE, Nama TEXT NOT NULL, Tipe TEXT,
    HargaBeli REAL, HargaJual REAL NOT NULL, Stok REAL DEFAULT 0,
    MinStok REAL DEFAULT 0, Satuan TEXT, Barcode TEXT,
    ID_Supplier INTEGER REFERENCES Supplier(ID_Supplier),
    IsiPerSlot REAL DEFAULT 0, Gambar TEXT);

-- Penjualan (Kasir): stok berkurang
CREATE TABLE IF NOT EXISTS Transaksi (
    ID_Transaksi INTEGER PRIMARY KEY AUTOINCREMENT,
    Tanggal TEXT NOT NULL, Total REAL NOT NULL DEFAULT 0, Bayar REAL DEFAULT 0,
    Kembalian REAL DEFAULT 0, Diskon REAL DEFAULT 0, PoinDipakai INTEGER DEFAULT 0,
    PoinDidapat INTEGER DEFAULT 0,
    ID_Pelanggan INTEGER REFERENCES Pelanggan(ID_Pelanggan));

CREATE TABLE IF NOT EXISTS Detail_Transaksi (
    ID_Detail INTEGER PRIMARY KEY AUTOINCREMENT,
    ID_Transaksi INTEGER NOT NULL REFERENCES Transaksi(ID_Transaksi),
    ID_Item INTEGER NOT NULL REFERENCES Item(ID_Item),
    Qty REAL NOT NULL DEFAULT 0, HargaSatuan REAL NOT NULL DEFAULT 0,
    DiskonItem REAL DEFAULT 0, Subtotal REAL NOT NULL DEFAULT 0);

-- Pembelian (Barang Masuk): stok bertambah
CREATE TABLE IF NOT EXISTS Pembelian (
    ID_Pembelian INTEGER PRIMARY KEY AUTOINCREMENT,
    Tanggal TEXT NOT NULL, Total REAL NOT NULL DEFAULT 0,
    ID_Supplier INTEGER NOT NULL REFERENCES Supplier(ID_Supplier));

CREATE TABLE IF NOT EXISTS Detail_Pembelian (
    ID_Detail INTEGER PRIMARY KEY AUTOINCREMENT,
    ID_Pembelian INTEGER NOT NULL REFERENCES Pembelian(ID_Pembelian),
    ID_Item INTEGER NOT NULL REFERENCES Item(ID_Item),
    Qty REAL NOT NULL, HargaBeli REAL NOT NULL, Subtotal REAL NOT NULL);

CREATE TABLE IF NOT EXISTS Pengaturan (Kunci TEXT PRIMARY KEY, Nilai TEXT);
INSERT OR IGNORE INTO Pengaturan VALUES ('KapasitasSlot', '100');";

        // View = query yang disimpan dengan nama. Nama kolomnya langsung dipakai halaman web.
        //   berstok : 1 bila barang punya stok (bukan Jasa / NonInventori)
        //   restok  : 1 bila stok sudah di batas minimum
        //   slot    : stok dibagi isi per slot, dibulatkan ke atas
        private static readonly string View = @"
DROP VIEW IF EXISTS v_Barang;
CREATE VIEW v_Barang AS
SELECT b.*,
       b.berstok AND b.stok <= b.minStok AS restok,
       CASE WHEN b.berstok AND b.stok > 0 AND b.isiPerSlot > 0
            THEN CAST(b.stok / b.isiPerSlot AS INTEGER) + (b.stok / b.isiPerSlot > CAST(b.stok / b.isiPerSlot AS INTEGER))
            ELSE 0 END AS slot
FROM (SELECT i.ID_Item AS id, i.Kode AS kode, i.Nama AS nama, i.Tipe AS tipe, i.HargaBeli AS hargaBeli,
             i.HargaJual AS harga, i.Stok AS stok, i.MinStok AS minStok, i.Satuan AS satuan, i.Barcode AS barcode,
             i.IsiPerSlot AS isiPerSlot, i.Gambar AS foto, i.ID_Supplier AS idSupplier,
             COALESCE(s.Nama_Supplier, '(tanpa supplier)') AS supplier,
             COALESCE(i.Tipe, 'Fisik') NOT IN ('Jasa', 'NonInventori') AS berstok
      FROM Item i LEFT JOIN Supplier s ON s.ID_Supplier = i.ID_Supplier) b;

DROP VIEW IF EXISTS v_Nota;
CREATE VIEW v_Nota AS
SELECT t.ID_Transaksi AS id, t.Tanggal AS tanggal, t.ID_Pelanggan AS idPelanggan,
       COALESCE(p.Nama, 'Pembeli umum') AS pelanggan, t.Total AS total, t.Bayar AS bayar, t.Kembalian AS kembalian,
       t.Diskon AS diskon, t.PoinDipakai AS poinDipakai, t.PoinDipakai * " + Toko.NilaiPoin + @" AS potonganPoin,
       t.PoinDidapat AS poinDidapat
FROM Transaksi t LEFT JOIN Pelanggan p ON p.ID_Pelanggan = t.ID_Pelanggan;";
    }
}
