using System;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ConnectionManager.Siapkan();
            Application.Run(new FormMenu());
        }
    }

    // Daftar semua layar. Dipakai menu utama dan halaman web. id = 0 pada form entri berarti data baru.
    public static class Layar
    {
        public static Form Buat(string nama, int id = 0)
        {
            switch (nama)
            {
                case "Kasir": return new FormKasir();
                case "Gudang": return new FormGudang();
                case "Pelanggan": return new FormPelanggan();
                case "Supplier": return new FormSupplier();
                case "entriBarang": return new FormItemEntri(id);
                case "entriPelanggan": return new FormPelangganEntri(id);
                case "entriSupplier": return new FormSupplierEntri(id);
                default: throw new ArgumentException("Layar tidak dikenal: " + nama);
            }
        }
    }
}
