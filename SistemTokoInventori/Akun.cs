using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;

namespace SistemTokoInventori
{
    // Login dan hak akses. Pemilik boleh semuanya. Petugas boleh mencatat keluar masuk serta menambah dan mengubah
    // barang dan supplier, tetapi tidak boleh menghapus, mengatur rak, mengatur pengguna, atau memulihkan data.
    public static class Akun
    {
        public const string Pemilik = "Pemilik", Petugas = "Petugas";

        public static long Id { get; private set; }          // 0 = belum masuk
        public static string Nama { get; private set; }
        public static string Peran { get; private set; }
        public static bool AdalahPemilik { get { return Id != 0 && Peran == Pemilik; } }

        private static int gagal;               // salah sandi berturut-turut
        private static Stopwatch kunci;         // setelah 5 kali salah, tunggu 30 detik. Stopwatch tidak terpengaruh jam laptop

        public static void Masuk(Db db, string username, string sandi)
        {
            Wajib(username != "" && sandi != "", "Isi ID dan sandi.");
            double tunggu = kunci == null ? 0 : 30 - kunci.Elapsed.TotalSeconds;
            Wajib(tunggu <= 0, "Terlalu banyak percobaan. Tunggu " + Math.Ceiling(tunggu) + " detik.");

            var p = db.Satu("SELECT * FROM Pengguna WHERE lower(Username)=lower(@p0)", username);
            if (p == null || !Cocok(sandi, (string)p["Sandi"]))
            {
                if (++gagal >= 5) { gagal = 0; kunci = Stopwatch.StartNew(); }
                throw new SalahIsian("ID atau sandi salah.");   // sengaja tidak menyebut mana yang salah
            }
            Wajib((string)p["Status"] == "Aktif", "Akun ini dinonaktifkan. Hubungi pemilik.");
            gagal = 0;
            Id = (long)p["ID_Pengguna"]; Nama = (string)p["Nama"]; Peran = (string)p["Peran"];
        }

        // Dipakai sebelum memulihkan cadangan: harus ada yang masih bisa masuk sebagai pemilik
        public static bool AdaPemilik(Db db)
        {
            return db.Angka("SELECT COUNT(*) FROM Pengguna WHERE Peran='Pemilik' AND Status='Aktif' AND length(Sandi)=69 AND substr(Sandi, 25, 1)=':'") > 0;
        }

        public static void Keluar() { Id = 0; Nama = Peran = null; }

        public static void HanyaPemilik() { Wajib(AdalahPemilik, "Hanya pemilik yang boleh melakukan ini."); }

        // ---------- Sandi ----------
        // Sandi tidak disimpan apa adanya, tetapi diacak satu arah (PBKDF2). Bentuk yang disimpan: garam:hasil.
        // Garam = angka acak per pengguna, supaya dua sandi yang sama tetap terlihat berbeda di database.
        public static string Acak(string sandi)
        {
            var garam = new byte[16];
            using (var acak = RandomNumberGenerator.Create()) acak.GetBytes(garam);
            return Convert.ToBase64String(garam) + ":" + Hitung(sandi, garam);
        }

        private static bool Cocok(string sandi, string tersimpan)
        {
            string[] bagian = tersimpan.Split(':');
            try { return bagian.Length == 2 && Hitung(sandi, Convert.FromBase64String(bagian[0])) == bagian[1]; }
            catch (ArgumentException) { return false; }   // sandi di database rusak
            catch (FormatException) { return false; }
        }

        private static string Hitung(string sandi, byte[] garam)
        {
            using (var h = new Rfc2898DeriveBytes(sandi, garam, 100000, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(h.GetBytes(32));
        }

        private static void Wajib(bool syarat, string pesan) { if (!syarat) throw new SalahIsian(pesan); }
    }
}
