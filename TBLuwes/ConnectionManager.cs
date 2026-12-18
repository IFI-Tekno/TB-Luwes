using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;

namespace TBLuwes
{
    // Koneksi ke 3 database SQLite terpisah.
    // File .db disimpan di folder aplikasi (bin\Debug); otomatis dibuat kalau belum ada.
    public static class ConnectionManager
    {
        public static SQLiteConnection GetBarang()    { return Get("DB_Barang.db",    BuatSqlBarang); }
        public static SQLiteConnection GetSupplier()  { return Get("DB_Supplier.db",  BuatSqlSupplier); }
        public static SQLiteConnection GetTransaksi() { return Get("DB_Transaksi.db", BuatSqlTransaksi); }

        private static SQLiteConnection Get(string file, string sqlCreate)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file);
                bool baru = !File.Exists(path);

                var conn = new SQLiteConnection("Data Source=" + path + ";Version=3;");
                conn.Open();

                if (baru)
                {
                    var cmd = new SQLiteCommand(sqlCreate, conn);
                    cmd.ExecuteNonQuery();
                }
                return conn;
            }
            catch (DllNotFoundException ex)
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                MessageBox.Show(
                    "Komponen SQLite belum lengkap (SQLite.Interop.dll tidak ditemukan).\n\n" +
                    "Solusi: Build → Rebuild Solution, lalu pastikan ada folder ini:\n" +
                    dir + "x64\\SQLite.Interop.dll\n" +
                    dir + "x86\\SQLite.Interop.dll\n\n" +
                    "Pesan asli: " + ex.Message,
                    "SQLite error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membuka database " + file + ":\n" + ex.Message,
                    "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        private const string BuatSqlBarang = @"
CREATE TABLE IF NOT EXISTS Barang (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    nama TEXT NOT NULL,
    satuan TEXT NOT NULL,
    harga INTEGER NOT NULL,
    stok INTEGER NOT NULL);
INSERT INTO Barang (nama, satuan, harga, stok) VALUES
('Semen 50kg','sak',65000,50),('Pasir','m3',200000,20),
('Batu Bata','pcs',1000,500),('Cat Tembok 5kg','pcs',85000,30);";

        private const string BuatSqlSupplier = @"
CREATE TABLE IF NOT EXISTS Supplier (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    nama TEXT NOT NULL,
    telepon TEXT NOT NULL);
INSERT INTO Supplier (nama, telepon) VALUES
('PT Sumber Bangunan','0812-1111-2222'),('CV Jaya Material','0856-3333-4444');";

        private const string BuatSqlTransaksi = @"
CREATE TABLE IF NOT EXISTS Transaksi (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    tanggal TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    nama_barang TEXT NOT NULL,
    qty INTEGER NOT NULL,
    total INTEGER NOT NULL);
INSERT INTO Transaksi (nama_barang, qty, total) VALUES
('Semen 50kg',2,130000),('Batu Bata',100,100000);";

        // Isi DataGridView dari sebuah SELECT
        public static void IsiGrid(DataGridView grid, SQLiteConnection conn, string select)
        {
            var da = new SQLiteDataAdapter(select, conn);
            var dt = new DataTable();
            da.Fill(dt);
            grid.DataSource = dt;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
    }
}
