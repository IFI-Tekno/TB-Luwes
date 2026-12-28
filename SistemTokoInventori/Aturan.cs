using System;
using System.Collections.Generic;
using System.Linq;

namespace SistemTokoInventori
{
    // Validasi di tingkat database. Satu daftar aturan dipakai untuk dua hal:
    //   1. Pasang()  : tiap aturan menjadi trigger SQLite, jadi data keliru ditolak walau diubah lewat DB Browser.
    //   2. Periksa() : mencari data yang sudah terlanjur melanggar aturan.
    public static class Aturan
    {
        private class Satu
        {
            public string Tabel, Kolom, Syarat, Pesan;
            public Satu(string tabel, string kolom, string syarat, string pesan) { Tabel = tabel; Kolom = kolom; Syarat = syarat; Pesan = pesan; }
        }

        // Tabel, kolom yang diawasi, syarat (NEW = baris yang akan disimpan), pesan bila dilanggar
        private static readonly Satu[] Daftar =
        {
            new Satu("Pelanggan", "Nama", "length(trim(NEW.Nama)) BETWEEN 1 AND 100", "Nama pelanggan wajib diisi, paling panjang 100 huruf."),
            new Satu("Pelanggan", "Telepon", "COALESCE(NEW.Telepon, '') = '' OR (length(NEW.Telepon) BETWEEN 6 AND 20 AND NEW.Telepon NOT GLOB '*[^0-9 +()-]*')", "Telepon hanya boleh berisi angka, spasi, + - ( ), panjang 6 sampai 20."),
            new Satu("Pelanggan", "Alamat", "length(COALESCE(NEW.Alamat, '')) <= 200", "Alamat paling panjang 200 huruf."),
            new Satu("Pelanggan", "Poin", Angka("Poin", 0, 1000000000) + " AND NEW.Poin = CAST(NEW.Poin AS INTEGER)", "Poin harus bilangan bulat, minimal 0."),
            new Satu("Pelanggan", "Nama, Telepon", "NOT EXISTS (SELECT 1 FROM Pelanggan x WHERE x.ID_Pelanggan <> NEW.ID_Pelanggan AND lower(x.Nama) = lower(NEW.Nama) AND COALESCE(x.Telepon, '') = COALESCE(NEW.Telepon, ''))", "Pelanggan dengan nama dan telepon ini sudah ada."),

            new Satu("Supplier", "Nama_Supplier", "length(trim(NEW.Nama_Supplier)) BETWEEN 1 AND 100", "Nama supplier wajib diisi, paling panjang 100 huruf."),
            new Satu("Supplier", "Kontak, Alamat", "length(COALESCE(NEW.Kontak, '')) <= 100 AND length(COALESCE(NEW.Alamat, '')) <= 200", "Kontak atau alamat terlalu panjang."),
            new Satu("Supplier", "Nama_Supplier", "NOT EXISTS (SELECT 1 FROM Supplier x WHERE x.ID_Supplier <> NEW.ID_Supplier AND lower(x.Nama_Supplier) = lower(NEW.Nama_Supplier))", "Supplier dengan nama ini sudah ada."),

            new Satu("Item", "Nama", "length(trim(NEW.Nama)) BETWEEN 1 AND 100", "Nama barang wajib diisi, paling panjang 100 huruf."),
            new Satu("Item", "Nama", "NOT EXISTS (SELECT 1 FROM Item x WHERE x.ID_Item <> NEW.ID_Item AND lower(x.Nama) = lower(NEW.Nama))", "Barang dengan nama ini sudah ada."),
            new Satu("Item", "Kode", "COALESCE(NEW.Kode, '') = '' OR NOT EXISTS (SELECT 1 FROM Item x WHERE x.ID_Item <> NEW.ID_Item AND lower(x.Kode) = lower(NEW.Kode))", "Kode ini sudah dipakai barang lain."),
            new Satu("Item", "Barcode", "COALESCE(NEW.Barcode, '') = '' OR NOT EXISTS (SELECT 1 FROM Item x WHERE x.ID_Item <> NEW.ID_Item AND x.Barcode = NEW.Barcode)", "Barcode ini sudah dipakai barang lain."),
            new Satu("Item", "Kode, Satuan, Barcode", "length(COALESCE(NEW.Kode, '')) <= 30 AND length(COALESCE(NEW.Satuan, '')) <= 20 AND length(COALESCE(NEW.Barcode, '')) <= 50", "Kode, satuan, atau barcode terlalu panjang."),
            new Satu("Item", "Tipe", "COALESCE(NEW.Tipe, 'Fisik') IN ('Fisik', 'Rakitan', 'NonInventori', 'Jasa')", "Tipe barang tidak dikenal."),
            new Satu("Item", "HargaJual", Angka("HargaJual", 0, Toko.MaksHarga) + " AND NEW.HargaJual > 0", "Harga jual harus lebih dari 0, paling besar Rp 1 miliar."),
            new Satu("Item", "HargaBeli", Angka("HargaBeli", 0, Toko.MaksHarga), "Harga beli harus angka 0 sampai Rp 1 miliar."),
            new Satu("Item", "Stok", Angka("Stok", 0, Toko.MaksJumlah), "Stok harus angka 0 sampai 1 juta."),
            new Satu("Item", "MinStok", Angka("MinStok", 0, Toko.MaksJumlah), "Stok minimum harus angka 0 sampai 1 juta."),
            new Satu("Item", "Stok, Tipe", "COALESCE(NEW.Stok, 0) = 0 OR COALESCE(NEW.Tipe, 'Fisik') NOT IN ('Jasa', 'NonInventori')", "Jasa dan NonInventori tidak punya stok. Isi stok dengan 0."),
            new Satu("Item", "IsiPerSlot", Angka("IsiPerSlot", 0, Toko.MaksJumlah) + " AND (COALESCE(NEW.IsiPerSlot, 0) = 0 OR NEW.IsiPerSlot >= 1)", "Isi per slot minimal 1, atau 0 bila tidak memakai rak."),
            new Satu("Item", "Gambar", "COALESCE(NEW.Gambar, '') NOT GLOB '*[^0-9A-Za-z._-]*'", "Nama file foto tidak sah."),

            new Satu("Transaksi", "Tanggal", Tanggal, "Tanggal nota harus berbentuk 2026-12-31 14:30."),
            new Satu("Transaksi", "Total, Bayar, Diskon", Angka("Total", 0, Toko.MaksUang) + " AND " + Angka("Bayar", 0, Toko.MaksUang) + " AND " + Angka("Diskon", 0, Toko.MaksUang), "Total, bayar, dan diskon harus angka, minimal 0."),
            new Satu("Transaksi", "Total, Bayar, Kembalian", "NEW.Bayar >= NEW.Total AND abs(NEW.Kembalian - (NEW.Bayar - NEW.Total)) < 1", "Uang bayar kurang, atau kembalian tidak sama dengan bayar dikurangi total."),
            new Satu("Transaksi", "PoinDipakai, PoinDidapat", Angka("PoinDipakai", 0, 1000000000) + " AND " + Angka("PoinDidapat", 0, 1000000000), "Poin pada nota tidak boleh minus."),
            new Satu("Detail_Transaksi", "Qty, HargaSatuan, DiskonItem, Subtotal", Angka("Qty", 0, Toko.MaksJumlah) + " AND NEW.Qty > 0 AND NEW.HargaSatuan >= 0 AND abs(NEW.Subtotal - (NEW.Qty * NEW.HargaSatuan - COALESCE(NEW.DiskonItem, 0))) < 1", "Jumlah harus lebih dari 0 dan subtotal harus sama dengan jumlah x harga."),

            new Satu("Pembelian", "Tanggal", Tanggal, "Tanggal barang masuk harus berbentuk 2026-12-31 14:30."),
            new Satu("Pembelian", "Total", Angka("Total", 0, Toko.MaksUang), "Total pembelian harus angka, minimal 0."),
            new Satu("Detail_Pembelian", "Qty, HargaBeli, Subtotal", Angka("Qty", 0, Toko.MaksJumlah) + " AND NEW.Qty > 0 AND NEW.HargaBeli > 0 AND abs(NEW.Subtotal - NEW.Qty * NEW.HargaBeli) < 1", "Jumlah dan harga harus lebih dari 0, dan subtotal harus sama dengan jumlah x harga."),

            new Satu("Pengaturan", "Nilai", "NEW.Kunci <> 'KapasitasSlot' OR (NEW.Nilai NOT GLOB '*[^0-9]*' AND CAST(NEW.Nilai AS INTEGER) BETWEEN 1 AND 10000)", "Kapasitas gudang harus 1 sampai 10.000 slot."),
        };

        private const string Tanggal = "NEW.Tanggal GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9] [0-9][0-9]:[0-9][0-9]*' AND length(NEW.Tanggal) <= 19 AND datetime(NEW.Tanggal) IS NOT NULL";

        // SQLite mau menyimpan teks di kolom angka, jadi jenis nilainya ikut diperiksa. NULL dianggap 0.
        private static string Angka(string kolom, long min, long maks)
        {
            return "typeof(COALESCE(NEW." + kolom + ", 0)) IN ('integer', 'real') AND COALESCE(NEW." + kolom + ", 0) BETWEEN " + min + " AND " + maks;
        }

        // ---------- 1. Trigger ----------
        public static void Lepas(Db db)
        {
            foreach (var t in db.Daftar("SELECT name FROM sqlite_master WHERE type='trigger'"))
                db.Jalankan("DROP TRIGGER \"" + ((string)t["name"]).Replace("\"", "\"\"") + "\"");
        }

        public static void Pasang(Db db)
        {
            for (int i = 0; i < Daftar.Length; i++)
                foreach (string kapan in new[] { "INSERT", "UPDATE OF " + Daftar[i].Kolom })
                    db.Jalankan("CREATE TRIGGER cek_" + i + "_" + kapan.Substring(0, 6) + " BEFORE " + kapan + " ON " + Daftar[i].Tabel +
                                " WHEN (" + Daftar[i].Syarat + ") IS NOT 1 BEGIN SELECT RAISE(ABORT, '" + Daftar[i].Pesan + "'); END");
        }

        // ---------- 2. Pemeriksaan (tombol "Periksa data") ----------
        // Hasil: daftar masalah, kosong bila semuanya benar
        public static List<string> Periksa(Db db)
        {
            var masalah = new List<string>();
            Action<string, string> cari = (pesan, sql) =>
            {
                long n = db.Angka("SELECT COUNT(*) FROM " + sql);
                if (n > 0) masalah.Add(pesan + " (" + n + " baris)");
            };

            if ((string)db.Satu("PRAGMA quick_check(1)").Values.First() != "ok") masalah.Add("File database rusak. Pulihkan dari cadangan.");
            cari("Ada data yang menunjuk ke data yang sudah tidak ada", "pragma_foreign_key_check");
            foreach (var a in Daftar) cari(a.Tabel + ": " + a.Pesan, a.Tabel + " AS NEW WHERE (" + a.Syarat + ") IS NOT 1");
            cari("Total nota tidak cocok dengan rincian barangnya",
                 "Transaksi t WHERE abs(Total - max(0, COALESCE((SELECT SUM(Subtotal) FROM Detail_Transaksi d WHERE d.ID_Transaksi = t.ID_Transaksi), 0) - COALESCE(Diskon, 0) - COALESCE(PoinDipakai, 0) * " + Toko.NilaiPoin + ")) >= 1");
            cari("Total barang masuk tidak cocok dengan rincian barangnya",
                 "Pembelian p WHERE abs(Total - COALESCE((SELECT SUM(Subtotal) FROM Detail_Pembelian d WHERE d.ID_Pembelian = p.ID_Pembelian), 0)) >= 1");
            return masalah;
        }

        public static string Laporan()
        {
            List<string> m;
            using (var db = new Db()) m = Periksa(db);
            return m.Count == 0 ? "Semua data sesuai aturan." : m.Count + " masalah ditemukan:\n\n- " + string.Join("\n- ", m.Take(10));
        }
    }
}
