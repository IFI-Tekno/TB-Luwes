using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SistemTokoInventori
{
    // Gambar barang: foto pilihan pengguna, atau ilustrasi bawaan sesuai nama barangnya
    public static class GambarBarang
    {
        public static readonly string FolderFoto = Path.Combine(ConnectionManager.Folder, "foto");

        // Kata pertama = nama kategori sekaligus nama file di Web\ilustrasi, sisanya kata kunci pada nama barang.
        // Diperiksa dari atas, jadi "Cat Kayu" masuk cat dan "Paku Beton" masuk paku.
        private static readonly string[][] DaftarKategori =
        {
            new[] { "semen", "semen", "mortar", "acian" },
            new[] { "cat", "cat", "thinner", "plamir", "vernis" },
            new[] { "pasir", "pasir", "kerikil", "split", "koral" },
            new[] { "bata", "bata", "hebel", "roster" },
            new[] { "paku", "paku", "baut", "sekrup", "engsel" },
            new[] { "keramik", "keramik", "granit", "ubin", "genteng" },
            new[] { "besi", "besi", "baja", "hollow", "wiremesh", "beton" },
            new[] { "pipa", "pipa", "paralon", "pvc", "talang" },
            new[] { "kayu", "kayu", "triplek", "papan", "reng", "balok" },
        };

        public static string Kategori(string nama, string tipe)
        {
            if (tipe == "Jasa") return "jasa";
            string n = nama.ToLower();
            var cocok = DaftarKategori.FirstOrDefault(k => k.Skip(1).Any(n.Contains));
            return cocok == null ? "umum" : cocok[0];
        }

        // Hanya huruf, angka, titik, dan strip, jadi tidak bisa menunjuk ke luar folder foto (misalnya ..\Toko.db)
        public static bool NamaSah(string nama) { return !string.IsNullOrEmpty(nama) && Regex.IsMatch(nama, @"^[0-9A-Za-z_-]+\.[0-9A-Za-z]+$"); }

        public static Image Ilustrasi(string nama)
        {
            return Baca(Path.Combine(ConnectionManager.Folder, "Web", "ilustrasi", nama + ".png"));
        }

        // Dibaca lewat memori supaya filenya tidak terkunci; null bila file tidak ada atau bukan gambar
        public static Image Baca(string path)
        {
            try { return Image.FromStream(new MemoryStream(File.ReadAllBytes(path))); }
            catch (Exception) { return null; }
        }

        public const long MaksUkuran = 10 * 1024 * 1024;

        // Salin foto ke folder aplikasi dan kembalikan nama filenya
        public static string SimpanFoto(string asal)
        {
            Directory.CreateDirectory(FolderFoto);
            string nama = Guid.NewGuid().ToString("N") + Path.GetExtension(asal).ToLower();
            File.Copy(asal, Path.Combine(FolderFoto, nama));
            return nama;
        }

        public static void HapusFoto(string nama)
        {
            if (NamaSah(nama)) File.Delete(Path.Combine(FolderFoto, nama));
        }
    }
}
