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
            new Satu("Pengguna", "Username", "length(NEW.Username) BETWEEN 3 AND 20 AND NEW.Username NOT GLOB '*[^0-9A-Za-z._-]*'", "ID harus 3 sampai 20 huruf atau angka, tanpa spasi."),
            new Satu("Pengguna", "Username", Tunggal("Pengguna", "Username"), "ID ini sudah dipakai pengguna lain."),
            new Satu("Pengguna", "Nama", Nama("Nama"), "Nama pengguna wajib diisi, paling panjang 100 huruf."),
            new Satu("Pengguna", "Sandi", "length(NEW.Sandi) = 69 AND substr(NEW.Sandi, 25, 1) = ':'", "Sandi harus disimpan dalam bentuk teracak. Buat lewat aplikasi."),
            new Satu("Pengguna", "Peran, Status", "NEW.Peran IN ('Pemilik', 'Petugas') AND NEW.Status IN ('Aktif', 'Nonaktif')", "Peran atau status tidak dikenal."),

            new Satu("Supplier", "Nama", Nama("Nama"), "Nama supplier wajib diisi, paling panjang 100 huruf."),
            new Satu("Supplier", "Nama", Tunggal("Supplier", "Nama"), "Supplier dengan nama ini sudah ada."),
            new Satu("Supplier", "Kontak, Alamat", "length(COALESCE(NEW.Kontak, '')) <= 100 AND length(COALESCE(NEW.Alamat, '')) <= 200", "Kontak atau alamat terlalu panjang."),

            new Satu("Rak", "Kode", "length(trim(NEW.Kode)) BETWEEN 1 AND 10", "Kode rak wajib diisi, paling panjang 10 huruf."),
            new Satu("Rak", "Kode", Tunggal("Rak", "Kode"), "Kode rak ini sudah dipakai."),
            new Satu("Rak", "Nama", Nama("Nama"), "Nama rak wajib diisi, paling panjang 100 huruf."),
            new Satu("Rak", "Kapasitas", Angka("Kapasitas", 1, 10000) + " AND NEW.Kapasitas = CAST(NEW.Kapasitas AS INTEGER)", "Kapasitas rak harus 1 sampai 10.000 slot."),
            new Satu("Rak", "Jenis", "NEW.Jenis = 'Normal' OR (NEW.Jenis = 'Bad stock' AND NOT EXISTS (SELECT 1 FROM Rak x WHERE x.Jenis = 'Bad stock' AND x.ID_Rak <> NEW.ID_Rak))", "Area bad stock hanya boleh satu."),

            new Satu("Barang", "Nama", Nama("Nama"), "Nama barang wajib diisi, paling panjang 100 huruf."),
            new Satu("Barang", "Nama", Tunggal("Barang", "Nama"), "Barang dengan nama ini sudah ada."),
            new Satu("Barang", "Kode", "length(COALESCE(NEW.Kode, '')) <= 30 AND (COALESCE(NEW.Kode, '') = '' OR " + Tunggal("Barang", "Kode") + ")", "Kode ini sudah dipakai barang lain, atau terlalu panjang."),
            new Satu("Barang", "Satuan", "length(trim(NEW.Satuan)) BETWEEN 1 AND 20", "Satuan wajib diisi, misalnya sak atau batang."),
            new Satu("Barang", "HargaBeli", Angka("HargaBeli", 0, Gudang.MaksHarga), "Harga beli harus angka 0 sampai Rp 1 miliar."),
            new Satu("Barang", "MinStok", Angka("MinStok", 0, Gudang.MaksJumlah), "Stok minimum harus angka 0 sampai 1 juta."),
            new Satu("Barang", "IsiPerSlot", Angka("IsiPerSlot", 1, Gudang.MaksJumlah), "Isi per slot minimal 1."),
            new Satu("Barang", "Gambar", "COALESCE(NEW.Gambar, '') NOT GLOB '*[^0-9A-Za-z._-]*'", "Nama file foto tidak sah."),
            new Satu("Barang", "ID_Supplier", "NEW.ID_Supplier IS NOT NULL", "Pilih suppliernya dulu."),
            new Satu("Barang", "ID_Rak", "EXISTS (SELECT 1 FROM Rak x WHERE x.ID_Rak = NEW.ID_Rak AND x.Jenis = 'Normal')", "Pilih raknya dulu. Area bad stock terisi sendiri dari barang cacat."),

            new Satu("Mutasi", "Tanggal", Tanggal, "Tanggal harus berbentuk 2026-12-31 14:30 dan tidak boleh di masa depan."),
            new Satu("Mutasi", "Jumlah", Angka("Jumlah", 0, Gudang.MaksJumlah) + " AND NEW.Jumlah > 0", "Jumlah harus lebih dari 0, paling banyak 1 juta."),
            new Satu("Mutasi", "Jenis, Alasan", string.Join(" OR ", Gudang.Alasan.Select(a => "(NEW.Jenis = '" + a.Key + "' AND NEW.Alasan IN ('" + string.Join("', '", a.Value) + "'))")), "Alasan tidak cocok dengan jenisnya."),
            new Satu("Mutasi", "Catatan", "length(COALESCE(NEW.Catatan, '')) <= 200", "Catatan paling panjang 200 huruf."),
        };

        // Keadaan gudang secara keseluruhan. Diperiksa SETELAH data berubah; bila dilanggar, perubahannya dibatalkan.
        // Isi kolom: nama, keadaan yang dilarang, pesan, lalu kapan diperiksa.
        private static readonly string[][] Keadaan =
        {
            new[] { "rak", "SELECT 1 FROM v_Rak WHERE terisi > kapasitas", "Rak tidak muat. Isi rak tidak boleh lebih dari 100%.",
                    "INSERT ON Mutasi WHEN NEW.Jenis NOT LIKE 'Keluar%'", "UPDATE ON Mutasi", "DELETE ON Mutasi WHEN OLD.Jenis NOT LIKE 'Masuk%'",
                    "UPDATE OF IsiPerSlot, ID_Rak ON Barang", "UPDATE OF Kapasitas ON Rak" },
            // Stok berjalan dihitung dari catatan pertama, jadi di tanggal mana pun tidak boleh minus
            new[] { "stok", "SELECT 1 FROM (SELECT SUM(baik) OVER w AS a, SUM(cacat) OVER w AS b FROM v_Mutasi WINDOW w AS (PARTITION BY idBarang ORDER BY tanggal, id)) WHERE a < -0.001 OR b < -0.001",
                    "Stok jadi minus pada salah satu tanggal. Periksa urutan catatannya.",
                    "INSERT ON Mutasi WHEN NEW.Jenis NOT LIKE 'Masuk%'", "UPDATE ON Mutasi", "DELETE ON Mutasi WHEN OLD.Jenis NOT LIKE 'Keluar%'" },
            new[] { "pemilik", "SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM Pengguna WHERE Peran = 'Pemilik' AND Status = 'Aktif')", "Harus ada minimal satu pemilik yang aktif.",
                    "UPDATE ON Pengguna", "DELETE ON Pengguna" },
            new[] { "area", "SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM Rak WHERE Jenis = 'Bad stock')", "Area bad stock tidak boleh dihapus.",
                    "UPDATE ON Rak", "DELETE ON Rak" },
        };

        private const string Tanggal = "NEW.Tanggal GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9] [0-9][0-9]:[0-9][0-9]' AND length(NEW.Tanggal) = 16 AND datetime(NEW.Tanggal) IS NOT NULL AND NEW.Tanggal <= strftime('%Y-%m-%d %H:%M', 'now', 'localtime', '+1 minute')";

        // SQLite mau menyimpan teks di kolom angka, jadi jenis nilainya ikut diperiksa. NULL dianggap 0.
        private static string Angka(string kolom, long min, long maks)
        {
            return "typeof(COALESCE(NEW." + kolom + ", 0)) IN ('integer', 'real') AND COALESCE(NEW." + kolom + ", 0) BETWEEN " + min + " AND " + maks;
        }

        private static string Nama(string kolom) { return "length(trim(NEW." + kolom + ")) BETWEEN 1 AND 100"; }

        // Tidak ada baris lain dengan isi yang sama (huruf besar kecil dianggap sama)
        private static string Tunggal(string tabel, string kolom)
        {
            return "NOT EXISTS (SELECT 1 FROM " + tabel + " x WHERE x.ID_" + tabel + " <> NEW.ID_" + tabel + " AND lower(x." + kolom + ") = lower(NEW." + kolom + "))";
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

            foreach (var k in Keadaan)
                for (int i = 3; i < k.Length; i++)
                    db.Jalankan("CREATE TRIGGER cek_" + k[0] + "_" + i + " AFTER " + k[i] + (k[i].Contains(" WHEN ") ? " AND" : " WHEN") + " EXISTS (" + k[1] + ") BEGIN SELECT RAISE(ABORT, '" + k[2] + "'); END");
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
            foreach (var k in Keadaan) cari(k[2], "(" + k[1] + ")");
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
