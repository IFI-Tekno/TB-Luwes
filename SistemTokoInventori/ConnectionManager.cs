using System;
using System.Data.SQLite;
using System.IO;

namespace SistemTokoInventori
{
    // Satu database SQLite: Toko.db (5 tabel berelasi)
    public static class ConnectionManager
    {
        public static SQLiteConnection Get()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Toko.db");
            bool baru = !File.Exists(path);

            var conn = new SQLiteConnection("Data Source=" + path + ";Version=3;");
            conn.Open();
            new SQLiteCommand("PRAGMA foreign_keys=ON;", conn).ExecuteNonQuery();

            if (baru)
            {
                new SQLiteCommand(Skema, conn).ExecuteNonQuery();
                new SQLiteCommand(Contoh, conn).ExecuteNonQuery();
            }
            return conn;
        }

        // ---------- Aturan bisnis yang dipakai beberapa form ----------
        // Total Transaksi = Σ Subtotal − Diskon (minimal 0); Kembalian = Bayar − Total;
        // Poin didapat = Total / 10.000 (hanya pelanggan terdaftar).
        // Stok berkurang saat barang masuk Detail_Transaksi dan kembali saat detail dihapus/diubah.
        // Barang bertipe Jasa / NonInventori tidak punya stok.

        public static object Skalar(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] nilai)
        {
            using (var cmd = Perintah(conn, tx, sql, nilai)) return cmd.ExecuteScalar();
        }

        public static int Jalankan(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] nilai)
        {
            using (var cmd = Perintah(conn, tx, sql, nilai)) return cmd.ExecuteNonQuery();
        }

        // Parameter ditulis @p0, @p1, ... sesuai urutan nilai
        static SQLiteCommand Perintah(SQLiteConnection conn, SQLiteTransaction tx, string sql, object[] nilai)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            for (int i = 0; i < nilai.Length; i++) cmd.Parameters.AddWithValue("@p" + i, nilai[i] ?? DBNull.Value);
            return cmd;
        }

        public static void UbahStok(SQLiteConnection conn, SQLiteTransaction tx, object idItem, double delta)
        {
            Jalankan(conn, tx, "UPDATE Item SET Stok = Stok + @p1 WHERE ID_Item=@p0 " +
                               "AND COALESCE(Tipe,'Fisik') NOT IN ('Jasa','NonInventori')", idItem, delta);
        }

        public static void UbahPoin(SQLiteConnection conn, SQLiteTransaction tx, object idPelanggan, long delta)
        {
            if (idPelanggan == null || idPelanggan == DBNull.Value || delta == 0) return;
            // Saldo poin tidak pernah di bawah 0 (data contoh awal bisa saja tidak sinkron)
            Jalankan(conn, tx, "UPDATE Pelanggan SET Poin = MAX(0, COALESCE(Poin,0) + @p1) WHERE ID_Pelanggan=@p0", idPelanggan, delta);
        }

        public static long PoinDari(decimal total, object idPelanggan)
        {
            if (idPelanggan == null || idPelanggan == DBNull.Value) return 0;
            return (long)Math.Floor(total / 10000m);
        }

        // Hitung ulang Total, Kembalian, PoinDidapat satu transaksi dari detailnya,
        // dan sesuaikan saldo poin pelanggan dengan selisih poin didapat.
        public static void HitungUlangTransaksi(SQLiteConnection conn, SQLiteTransaction tx, object idTransaksi)
        {
            object idPelanggan = null; decimal diskon = 0, bayar = 0; long poinLama = 0;
            using (var cmd = Perintah(conn, tx, "SELECT ID_Pelanggan, Diskon, Bayar, PoinDidapat FROM Transaksi WHERE ID_Transaksi=@p0",
                                      new[] { idTransaksi }))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) return;
                idPelanggan = r["ID_Pelanggan"];
                diskon = Convert.ToDecimal(r["Diskon"] is DBNull ? 0 : r["Diskon"]);
                bayar = Convert.ToDecimal(r["Bayar"] is DBNull ? 0 : r["Bayar"]);
                poinLama = Convert.ToInt64(r["PoinDidapat"] is DBNull ? 0 : r["PoinDidapat"]);
            }
            decimal jumlah = Convert.ToDecimal(Skalar(conn, tx,
                "SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@p0", idTransaksi));
            decimal total = Math.Max(0, jumlah - diskon);
            long poinBaru = PoinDari(total, idPelanggan);
            Jalankan(conn, tx, "UPDATE Transaksi SET Total=@p1, Kembalian=@p2, PoinDidapat=@p3 WHERE ID_Transaksi=@p0",
                     idTransaksi, (double)total, (double)(bayar - total), poinBaru);
            UbahPoin(conn, tx, idPelanggan, poinBaru - poinLama);
        }

        private const string Skema = @"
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
    ID_Supplier INTEGER REFERENCES Supplier(ID_Supplier));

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
    DiskonItem REAL DEFAULT 0, Subtotal REAL NOT NULL DEFAULT 0);";

        private const string Contoh = @"
INSERT INTO Pelanggan (Nama,Telepon,Alamat,Poin) VALUES
('Budi Santoso','0812-1111-2222','Sleman',23),
('Siti Aminah','0856-3333-4444','Yogyakarta',25);

INSERT INTO Supplier (Nama_Supplier,Kontak,Alamat) VALUES
('PT Sumber Bangunan','0812-1111-2222','Jakarta'),
('CV Jaya Material','0856-3333-4444','Bekasi');

INSERT INTO Item (Kode,Nama,Tipe,HargaBeli,HargaJual,Stok,MinStok,Satuan,Barcode,ID_Supplier) VALUES
('SMN-01','Semen 50kg','Fisik',60000,65000,50,5,'sak','8990000001',1),
('CAT-01','Cat Tembok 5kg','Fisik',75000,85000,30,3,'pcs','8990000002',1),
('PAS-01','Pasir','Fisik',170000,200000,20,2,'m3','',2),
('BBT-01','Batu Bata','Fisik',900,1100,500,50,'pcs','',2);

INSERT INTO Transaksi (Tanggal,Total,Bayar,Kembalian,Diskon,PoinDipakai,PoinDidapat,ID_Pelanggan) VALUES
('2026-12-20 10:30',130000,150000,20000,0,0,13,1);

INSERT INTO Detail_Transaksi (ID_Transaksi,ID_Item,Qty,HargaSatuan,DiskonItem,Subtotal) VALUES
(1,1,2,65000,0,130000);";
    }
}
