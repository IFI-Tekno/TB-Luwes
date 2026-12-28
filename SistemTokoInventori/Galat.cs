using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;

namespace SistemTokoInventori
{
    // Kesalahan isian. Pesannya ditampilkan apa adanya ke pengguna.
    public class SalahIsian : Exception { public SalahIsian(string pesan) : base(pesan) { } }

    // Mengubah semua jenis galat menjadi kalimat yang dimengerti pengguna
    public static class Galat
    {
        public static string Pesan(Exception ex)
        {
            if (ex is SalahIsian) return ex.Message;
            if (ex is SQLiteException) return PesanSQLite((SQLiteException)ex);
            if (ex is IOException || ex is UnauthorizedAccessException) return "File tidak bisa dibaca atau ditulis. " + ex.Message;
            if (ex is FormatException || ex is OverflowException || ex is InvalidCastException || ex is KeyNotFoundException || ex is ArgumentException || ex is NullReferenceException)
                return "Isian tidak bisa dibaca. Periksa lagi angka dan pilihannya.";
            return "Terjadi kesalahan: " + ex.Message;
        }

        private static string PesanSQLite(SQLiteException ex)
        {
            switch ((SQLiteErrorCode)((int)ex.ResultCode & 255))   // 8 bit terakhir = kode utamanya
            {
                case SQLiteErrorCode.Constraint:
                    string isi = ex.Message.Split('\n').Last().Trim();   // baris terakhir = pesan dari trigger di Aturan.cs
                    return isi.StartsWith("FOREIGN KEY") ? "Data ini terhubung ke data lain, jadi tidak bisa disimpan atau dihapus."
                         : isi.StartsWith("UNIQUE") ? "Data yang sama sudah ada." : isi;
                case SQLiteErrorCode.Busy:
                case SQLiteErrorCode.Locked: return "Database sedang dipakai program lain, misalnya DB Browser. Tutup dulu lalu coba lagi.";
                case SQLiteErrorCode.ReadOnly:
                case SQLiteErrorCode.CantOpen: return "Toko.db tidak bisa ditulis. Pindahkan folder aplikasi ke tempat lain, misalnya Documents.";
                case SQLiteErrorCode.Full: return "Penyimpanan penuh. Data belum tersimpan.";
                case SQLiteErrorCode.Corrupt:
                case SQLiteErrorCode.NotADb: return "Toko.db rusak. Pulihkan dari cadangan.";
                case SQLiteErrorCode.Error:
                    if (ex.Message.Contains("no such table")) return "Toko.db hilang atau diganti saat aplikasi terbuka. Tutup lalu buka lagi aplikasinya.";
                    goto default;
                default: return "Database bermasalah: " + ex.Message;
            }
        }
    }
}
