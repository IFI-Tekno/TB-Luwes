using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormPenggunaEntri : FormEntri
    {
        private readonly TextBox txtSandi, txtUlang;

        public FormPenggunaEntri(int id) : base("Pengguna", "Pengguna", "ID_Pengguna", id, new Size(480, 400), "pengguna")
        {
            Teks("Username", "ID masuk", 88, 180, 20);
            Teks("Nama", "Nama", 122);
            Pilihan("Peran", "Peran", 156, Akun.Petugas, Akun.Pemilik);
            Pilihan("Status", "Status", 190, "Aktif", "Nonaktif");
            txtSandi = Bebas(new TextBox { UseSystemPasswordChar = true, MaxLength = 100 }, "Sandi", 234, 220);
            txtUlang = Bebas(new TextBox { UseSystemPasswordChar = true, MaxLength = 100 }, "Ulangi sandi", 268, 220);
            if (id != 0) Controls.Add(new Label { Text = "Kosongkan bila sandinya tidak diganti.", Location = new Point(134, 296), AutoSize = true, ForeColor = Ui.Redup });
        }

        protected override void Periksa(Db db, Dictionary<string, object> data)
        {
            Wajib(data["Username"] != null && data["Nama"] != null, "ID masuk dan nama wajib diisi.");
            if (Id != 0 && txtSandi.Text == "" && txtUlang.Text == "") return;   // sandi tidak diganti
            Wajib(txtSandi.Text.Length >= 8, "Sandi minimal 8 huruf.");
            Wajib(txtSandi.Text == txtUlang.Text, "Sandi dan ulangannya tidak sama.");
            data["Sandi"] = Akun.Acak(txtSandi.Text);
        }
    }
}
