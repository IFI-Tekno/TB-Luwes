using System.Collections.Generic;
using System.Drawing;

namespace SistemTokoInventori
{
    public class FormSupplierEntri : FormEntri
    {
        public FormSupplierEntri(int id) : base("Supplier", "Supplier", "ID_Supplier", id, new Size(480, 286), "supplier")
        {
            Teks("Nama_Supplier", "Nama", 88);
            Teks("Kontak", "Kontak", 122);
            Teks("Alamat", "Alamat", 156, 300, 200);
        }

        protected override void Periksa(Db db, Dictionary<string, object> data) { Wajib(data["Nama_Supplier"] != null, "Nama supplier wajib diisi."); }
    }
}
