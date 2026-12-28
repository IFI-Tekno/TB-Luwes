using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormMutasiEntri : FormEntri
    {
        private readonly ComboBox cboJenis, cboAlasan;

        public FormMutasiEntri(int id) : base("Catatan Keluar Masuk", "Mutasi", "ID_Mutasi", id, new Size(520, 400), "mutasi")
        {
            Tanggal("Tanggal", "Tanggal", 88);
            cboJenis = Pilihan("Jenis", "Jenis", 122, Gudang.Alasan.Keys.ToArray());
            cboAlasan = Pilihan("Alasan", "Alasan", 156);
            PilihanTabel("ID_Barang", "Barang", 190, "SELECT ID_Barang AS ID, Nama FROM Barang ORDER BY 2", "(pilih barang)");
            Angka("Jumlah", "Jumlah", 224, 2);
            Teks("Catatan", "Catatan", 258, 340, 200);
            cboJenis.SelectedIndexChanged += (s, e) => IsiAlasan();
            IsiAlasan();
        }

        // Pilihan alasan mengikuti jenisnya
        private void IsiAlasan()
        {
            cboAlasan.Items.Clear();
            cboAlasan.Items.AddRange(Gudang.Alasan[(string)cboJenis.SelectedItem]);
            cboAlasan.SelectedIndex = 0;
        }

        protected override void Periksa(Db db, Dictionary<string, object> data)
        {
            Wajib(!(data["ID_Barang"] is DBNull), "Pilih barangnya dulu.");
            Gudang.Periksa(db, (string)data["Jenis"], (long)data["ID_Barang"], (decimal)data["Jumlah"], Id);
            if (Id == 0) data["ID_Pengguna"] = Akun.Id;
        }

        protected override void Tersimpan(Db db)
        {
            var penuh = Gudang.Peringatan(db);
            if (penuh.Count > 0) MessageBox.Show("Tersimpan. Perhatikan rak yang hampir penuh:\n\n- " + string.Join("\n- ", penuh), "Kapasitas gudang");
        }
    }
}
