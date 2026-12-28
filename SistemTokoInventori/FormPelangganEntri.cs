using System.Collections.Generic;
using System.Drawing;

namespace SistemTokoInventori
{
    public class FormPelangganEntri : FormEntri
    {
        public FormPelangganEntri(int id) : base("Pelanggan", "Pelanggan", "ID_Pelanggan", id, new Size(480, 320), "pelanggan")
        {
            Teks("Nama", "Nama", 88);
            Teks("Telepon", "Telepon", 122, 300, 20);
            Teks("Alamat", "Alamat", 156, 300, 200);
            Angka("Poin", "Poin", 190);
        }

        protected override void Periksa(Db db, Dictionary<string, object> data) { Wajib(data["Nama"] != null, "Nama wajib diisi."); }
    }
}
