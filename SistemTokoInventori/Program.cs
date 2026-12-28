using System;
using System.Data.SQLite;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("id-ID", false);   // angka tampil 60.000 dan 2,5 di semua komputer
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show(Galat.Pesan(e.Exception), "TB. Luwes");   // galat tak terduga tidak menutup aplikasi

            // Klik dua kali ikon aplikasi tidak membuka dua aplikasi yang saling menimpa data
            bool pertama;
            using (new Mutex(true, "TB-Luwes", out pertama))
            {
                if (!pertama) { MessageBox.Show("TB. Luwes sudah terbuka. Lihat di taskbar.", "TB. Luwes"); return; }
                if (!SiapkanData()) return;
                using (var login = new FormLogin())
                    if (login.ShowDialog() != DialogResult.OK) return;
                Application.Run(new FormMenu());
            }
        }

        private static bool SiapkanData()
        {
            try { ConnectionManager.Siapkan(); return true; }
            catch (Exception ex)
            {
                var kode = ex is SQLiteException ? ((SQLiteException)ex).ResultCode : SQLiteErrorCode.Ok;
                bool rusak = kode == SQLiteErrorCode.Corrupt || kode == SQLiteErrorCode.NotADb;
                if (!rusak) { MessageBox.Show(Galat.Pesan(ex), "TB. Luwes tidak bisa dibuka"); return false; }
                if (!Ui.Yakin("Toko.db rusak dan tidak bisa dibaca. Simpan file itu dengan nama lain, lalu mulai dengan data contoh? Setelah terbuka, cadangan bisa dipulihkan dari menu.")) return false;
                ConnectionManager.MulaiBaru();
                return true;
            }
        }
    }

    // Daftar semua layar. Dipakai menu utama dan halaman web. id = 0 pada form entri berarti data baru.
    public static class Layar
    {
        public static Form Buat(string nama, int id = 0)
        {
            // Layar yang hanya untuk pemilik. Petugas boleh mencatat mutasi baru (id 0), tetapi tidak mengubah yang lama.
            if (nama == "Pengguna" || nama == "entriPengguna" || nama == "entriRak" || (nama == "entriMutasi" && id != 0)) Akun.HanyaPemilik();

            switch (nama)
            {
                case "Gudang": return new FormGudang();
                case "Barang": return new FormBarang();
                case "Rak": return new FormRak();
                case "Mutasi": return new FormMutasi();
                case "Supplier": return new FormSupplier();
                case "Pengguna": return new FormPengguna();
                case "entriBarang": return new FormBarangEntri(id);
                case "entriRak": return new FormRakEntri(id);
                case "entriMutasi": return new FormMutasiEntri(id);
                case "entriSupplier": return new FormSupplierEntri(id);
                case "entriPengguna": return new FormPenggunaEntri(id);
                default: throw new ArgumentException("Layar tidak dikenal: " + nama);
            }
        }
    }
}
