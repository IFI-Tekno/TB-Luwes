using System;
using System.Data.SQLite;
using System.IO;

namespace SistemTokoInventori
{
    // Membuka koneksi ke Toko.db dan menyiapkan isinya (tabel, view, data contoh, trigger)
    public static class ConnectionManager
    {
        public static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string FileDb = Path.Combine(Folder, "Toko.db");

        public static SQLiteConnection Get() { return Buka(FileDb); }

        public static SQLiteConnection Buka(string file)
        {
            // Builder dipakai supaya nama file yang berisi titik koma tidak terbaca sebagai pengaturan
            var conn = new SQLiteConnection(new SQLiteConnectionStringBuilder { DataSource = file, ForeignKeys = true, DefaultTimeout = 5 }.ToString());
            conn.Open();
            return conn;
        }

        // Dipanggil sekali saat aplikasi dibuka (Program.cs)
        public static void Siapkan()
        {
            if (VersiLama()) Singkirkan("Toko-versi-kasir-");
            bool baru = !File.Exists(FileDb) || new FileInfo(FileDb).Length == 0;
            using (var db = new Db())
                db.Transaksi(() =>   // kalau terputus di tengah, tidak ada database setengah jadi
                {
                    Aturan.Lepas(db);
                    db.Jalankan(Tabel);
                    db.Jalankan(View);
                    if (baru) DataContoh.Isi(db);
                    Aturan.Pasang(db);
                });
        }

        // Toko.db dari versi Kasir (punya tabel Item) tidak cocok lagi, jadi disimpan dengan nama lain
        private static bool VersiLama()
        {
            if (!File.Exists(FileDb)) return false;
            using (var db = new Db()) return db.Angka("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Item', 'Mutasi')") == 1 && db.Angka("SELECT COUNT(*) FROM sqlite_master WHERE name='Item'") == 1;
        }

        // Toko.db yang rusak tidak dihapus, hanya diganti namanya, lalu dibuat yang baru
        public static void MulaiBaru()
        {
            Singkirkan("Toko-rusak-");
            Siapkan();
        }

        private static void Singkirkan(string awalan) { File.Move(FileDb, Path.Combine(Folder, awalan + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".db")); }

        private const string Tabel = @"
CREATE TABLE IF NOT EXISTS Pengguna (
    ID_Pengguna INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL, Nama TEXT NOT NULL,
    Sandi TEXT NOT NULL,                         -- sudah diacak, lihat Akun.Acak
    Peran TEXT NOT NULL, Status TEXT NOT NULL DEFAULT 'Aktif');

CREATE TABLE IF NOT EXISTS Supplier (
    ID_Supplier INTEGER PRIMARY KEY AUTOINCREMENT,
    Nama TEXT NOT NULL, Kontak TEXT, Alamat TEXT);

CREATE TABLE IF NOT EXISTS Rak (
    ID_Rak INTEGER PRIMARY KEY AUTOINCREMENT,
    Kode TEXT NOT NULL, Nama TEXT NOT NULL,
    Kapasitas INTEGER NOT NULL,                  -- jumlah slot
    Jenis TEXT NOT NULL DEFAULT 'Normal');       -- Normal, atau Bad stock (hanya satu)

CREATE TABLE IF NOT EXISTS Barang (
    ID_Barang INTEGER PRIMARY KEY AUTOINCREMENT,
    Kode TEXT, Nama TEXT NOT NULL, Satuan TEXT NOT NULL, HargaBeli REAL NOT NULL DEFAULT 0,
    IsiPerSlot REAL NOT NULL, MinStok REAL NOT NULL DEFAULT 0, Gambar TEXT,
    ID_Supplier INTEGER NOT NULL REFERENCES Supplier(ID_Supplier),
    ID_Rak INTEGER NOT NULL REFERENCES Rak(ID_Rak));

-- Buku keluar masuk. Stok tidak disimpan, tetapi dihitung dari tabel ini.
CREATE TABLE IF NOT EXISTS Mutasi (
    ID_Mutasi INTEGER PRIMARY KEY AUTOINCREMENT,
    Tanggal TEXT NOT NULL, Jenis TEXT NOT NULL, Jumlah REAL NOT NULL, Alasan TEXT NOT NULL, Catatan TEXT,
    ID_Barang INTEGER NOT NULL REFERENCES Barang(ID_Barang),
    ID_Pengguna INTEGER NOT NULL REFERENCES Pengguna(ID_Pengguna));
CREATE INDEX IF NOT EXISTS ix_Mutasi_Barang ON Mutasi(ID_Barang, Tanggal);";

        // View = query yang disimpan dengan nama. Nama kolomnya langsung dipakai halaman web.
        private static readonly string View = @"
DROP VIEW IF EXISTS v_Rak; DROP VIEW IF EXISTS v_Barang; DROP VIEW IF EXISTS v_Mutasi;

-- baik / cacat = pengaruh mutasi ke stok di rak dan ke bad stock (+ atau -)
CREATE VIEW v_Mutasi AS
SELECT m.ID_Mutasi AS id, m.Tanggal AS tanggal, m.Jenis AS jenis, m.Jumlah AS jumlah, m.Alasan AS alasan, m.Catatan AS catatan,
       m.ID_Barang AS idBarang, b.Nama AS barang, b.Satuan AS satuan, b.ID_Supplier AS idSupplier, p.Nama AS pengguna,
       m.Jumlah * CASE m.Jenis WHEN 'Masuk' THEN 1 WHEN 'Keluar' THEN -1 WHEN 'Pindah ke bad stock' THEN -1 ELSE 0 END AS baik,
       m.Jumlah * CASE m.Jenis WHEN 'Masuk cacat' THEN 1 WHEN 'Pindah ke bad stock' THEN 1 WHEN 'Keluar bad stock' THEN -1 ELSE 0 END AS cacat
FROM Mutasi m JOIN Barang b ON b.ID_Barang = m.ID_Barang JOIN Pengguna p ON p.ID_Pengguna = m.ID_Pengguna;

-- stok      : jumlah semua mutasi
-- slot      : stok dibagi isi per slot, dibulatkan ke atas
-- keluar30  : yang terjual atau dipakai selama 30 hari terakhir
-- hariHabis : stok dibagi rata-rata keluar per hari; NULL bila tidak ada yang keluar
-- diam      : sudah berapa hari tidak ada yang keluar
-- saranBeli : supaya cukup 30 hari dan minimal 2 x stok minimum; 0 bila belum perlu
CREATE VIEW v_Barang AS
WITH jumlah AS (
    SELECT idBarang, round(SUM(baik), 2) AS stok, round(SUM(cacat), 2) AS cacat, MIN(tanggal) AS pertama,
           SUM(CASE WHEN alasan IN ('Terjual', 'Dipakai sendiri') AND tanggal >= datetime('now', 'localtime', '-30 days') THEN jumlah ELSE 0 END) AS keluar30,
           MAX(CASE WHEN alasan IN ('Terjual', 'Dipakai sendiri') THEN tanggal END) AS terakhirKeluar
    FROM v_Mutasi GROUP BY idBarang),
dasar AS (
    SELECT b.ID_Barang AS id, b.Kode AS kode, b.Nama AS nama, b.Satuan AS satuan, b.HargaBeli AS hargaBeli, b.IsiPerSlot AS isiPerSlot,
           b.MinStok AS minStok, b.Gambar AS foto, b.ID_Supplier AS idSupplier, s.Nama AS supplier, b.ID_Rak AS idRak, r.Kode AS rak,
           COALESCE(j.stok, 0) AS stok, COALESCE(j.cacat, 0) AS cacat, COALESCE(j.keluar30, 0) AS keluar30, j.terakhirKeluar AS terakhirKeluar,
           CAST(julianday('now', 'localtime') - julianday(COALESCE(j.terakhirKeluar, j.pertama)) AS INTEGER) AS diam
    FROM Barang b JOIN Supplier s ON s.ID_Supplier = b.ID_Supplier JOIN Rak r ON r.ID_Rak = b.ID_Rak LEFT JOIN jumlah j ON j.idBarang = b.ID_Barang),
ramal AS (
    SELECT *, stok <= minStok AS restok, CASE WHEN keluar30 > 0 THEN CAST(stok / (keluar30 / 30.0) AS INTEGER) END AS hariHabis,
           " + Slot("stok") + @" AS slot, " + Slot("cacat") + @" AS slotCacat FROM dasar)
SELECT *, CASE WHEN restok OR COALESCE(hariHabis, 999) <= 14 THEN " + KeAtas("max(keluar30, minStok * 2) - stok") + @" ELSE 0 END AS saranBeli FROM ramal;

-- terisi : jumlah slot yang dipakai
CREATE VIEW v_Rak AS
WITH b AS (SELECT idRak, slot, slotCacat FROM v_Barang)
SELECT r.ID_Rak AS id, r.Kode AS kode, r.Nama AS nama, r.Kapasitas AS kapasitas, r.Jenis AS jenis,
       COALESCE(CASE WHEN r.Jenis = 'Bad stock' THEN (SELECT SUM(slotCacat) FROM b) ELSE (SELECT SUM(slot) FROM b WHERE idRak = r.ID_Rak) END, 0) AS terisi,
       (SELECT COUNT(*) FROM Barang x WHERE x.ID_Rak = r.ID_Rak) AS barang
FROM Rak r;";

        // SQLite bawaan belum tentu punya CEIL, jadi dibulatkan ke atas dengan cara ini. Hasil minus menjadi 0.
        private static string KeAtas(string x) { return "max(0, CAST(" + x + " AS INTEGER) + (" + x + " > CAST(" + x + " AS INTEGER)))"; }
        private static string Slot(string kolom) { return KeAtas("round(" + kolom + " / isiPerSlot, 6)"); }
    }
}
