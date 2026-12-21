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
('Budi Santoso','0812-1111-2222','Sleman',10),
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
