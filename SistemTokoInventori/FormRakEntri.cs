using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormRakEntri : FormEntri
    {
        public FormRakEntri(int id) : base("Rak", "Rak", "ID_Rak", id, new Size(480, 300), "rak")
        {
            Teks("Kode", "Kode", 88, 100, 10).CharacterCasing = CharacterCasing.Upper;
            Teks("Nama", "Nama", 122);
            Angka("Kapasitas", "Kapasitas", 156).Maximum = 10000;
            Controls.Add(new Label { Text = "slot", Location = new Point(292, 159), AutoSize = true, ForeColor = Ui.Redup });
        }

        protected override void Periksa(Db db, Dictionary<string, object> data)
        {
            Wajib(data["Kode"] != null && data["Nama"] != null, "Kode dan nama rak wajib diisi.");
            decimal kapasitas = (decimal)data["Kapasitas"];
            Wajib(kapasitas >= 1, "Kapasitas minimal 1 slot.");
            long terisi = db.Angka("SELECT terisi FROM v_Rak WHERE id=@p0", Id);
            Wajib(kapasitas >= terisi, "Rak ini sudah terisi " + terisi + " slot, jadi kapasitasnya tidak boleh kurang dari itu.");
        }
    }
}
