using System;
using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Mencadangkan dan memulihkan Toko.db memakai fitur backup bawaan SQLite.
    // Hasil cadangan adalah file SQLite biasa, jadi bisa dibuka di DB Browser. Foto barang (folder foto) tidak ikut.
    public static class Cadangan
    {
        private const string Filter = "Database SQLite|*.db";

        // ---------- Dipanggil tombol di menu. Hasil: keterangan untuk pengguna, "" bila dibatalkan ----------
        public static string PilihLaluSimpan(Form induk)
        {
            Akun.HanyaPemilik();
            using (var dlg = new SaveFileDialog { Filter = Filter, FileName = "TB-Luwes-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm") + ".db" })
            {
                if (dlg.ShowDialog(induk) != DialogResult.OK) return "";
                Simpan(dlg.FileName);
                return "Data dicadangkan ke " + Path.GetFileName(dlg.FileName) + ".";
            }
        }

        public static string PilihLaluPulihkan(Form induk)
        {
            Akun.HanyaPemilik();
            using (var dlg = new OpenFileDialog { Filter = Filter })
            {
                if (dlg.ShowDialog(induk) != DialogResult.OK) return "";
                if (!Ui.Yakin("Ganti semua data sekarang dengan isi " + Path.GetFileName(dlg.FileName) + "? Setelah itu masuk lagi memakai akun yang ada di cadangan.")) return "";
                string hasil = "Data dipulihkan. Data sebelumnya disimpan di folder cadangan, file " + Pulihkan(dlg.FileName) + ".";
                Akun.Keluar();   // daftar penggunanya ikut berganti, jadi harus masuk lagi
                using (var db = new Db())
                    return Aturan.Periksa(db).Count == 0 ? hasil : hasil + " Ada isi yang tidak sesuai aturan, klik Periksa data.";
            }
        }

        // ---------- Inti ----------
        public static void Simpan(string tujuan)
        {
            Wajib(!SamaDenganDataAktif(tujuan), "Pilih nama atau folder lain. File itu sedang dipakai aplikasi.");
            File.Delete(tujuan);   // tidak apa-apa bila filenya belum ada
            Salin(ConnectionManager.FileDb, tujuan);
        }

        // Mengembalikan nama file yang berisi data sebelum dipulihkan
        public static string Pulihkan(string asal)
        {
            // 1. Pastikan file yang dipilih utuh dan memang milik aplikasi ini
            Wajib(!SamaDenganDataAktif(asal), "File itu data yang sedang dipakai. Pilih file cadangan.");
            Wajib(Sah(asal), "File ini rusak atau bukan cadangan TB. Luwes. Data sekarang tidak diubah.");

            // 2. Simpan dulu data sekarang, untuk berjaga-jaga kalau salah pilih file
            string folder = Path.Combine(ConnectionManager.Folder, "cadangan");
            Directory.CreateDirectory(folder);
            string pengaman = "sebelum-pulih-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".db";
            Simpan(Path.Combine(folder, pengaman));

            // 3. Timpa data sekarang
            try
            {
                Salin(asal, ConnectionManager.FileDb);
                ConnectionManager.Siapkan();
                using (var db = new Db()) Wajib(Akun.AdaPemilik(db), "Di cadangan ini tidak ada akun pemilik yang bisa masuk. Data sekarang tidak diubah.");
            }
            catch (Exception ex)
            {
                Salin(Path.Combine(folder, pengaman), ConnectionManager.FileDb);   // kembali ke data semula
                ConnectionManager.Siapkan();
                if (ex is SalahIsian) throw;
                throw new SalahIsian("Isi cadangan ini tidak cocok dengan TB. Luwes. Data sekarang tidak diubah.");
            }
            return pengaman;
        }

        private static void Salin(string asal, string tujuan)
        {
            using (var dari = ConnectionManager.Buka(asal))
            using (var ke = ConnectionManager.Buka(tujuan))
                dari.BackupDatabase(ke, "main", "main", -1, null, 0);   // -1 = semua halaman sekaligus
        }

        private static bool Sah(string file)
        {
            try
            {
                using (var conn = ConnectionManager.Buka(file))
                using (var utuh = new SQLiteCommand("PRAGMA integrity_check", conn))
                using (var tabel = new SQLiteCommand("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Pengguna', 'Supplier', 'Rak', 'Barang', 'Mutasi')", conn))
                    return (string)utuh.ExecuteScalar() == "ok" && (long)tabel.ExecuteScalar() == 5;
            }
            catch (SQLiteException) { return false; }   // bukan file SQLite
        }

        private static bool SamaDenganDataAktif(string file)
        {
            return string.Equals(Path.GetFullPath(file), Path.GetFullPath(ConnectionManager.FileDb), StringComparison.OrdinalIgnoreCase);
        }

        private static void Wajib(bool syarat, string pesan) { if (!syarat) throw new SalahIsian(pesan); }
    }
}
