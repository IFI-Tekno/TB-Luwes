using System;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Layar masuk. Sepenuhnya WinForms, jadi tetap jalan walau WebView2 tidak ada.
    public class FormLogin : Form
    {
        private readonly TextBox txtId = new TextBox { MaxLength = 20 };
        private readonly TextBox txtSandi = new TextBox { MaxLength = 100, UseSystemPasswordChar = true };
        private readonly Label lblGalat = new Label { ForeColor = Ui.Bahaya, Font = Ui.Tebal };

        public FormLogin()
        {
            Text = "Masuk ke TB. Luwes";
            Font = Ui.Biasa;
            BackColor = Color.White;
            ClientSize = new Size(720, 400);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            // Kiri: gambar
            var kiri = new Panel { Bounds = new Rectangle(0, 0, 320, 400), BackColor = Ui.Gelap };
            kiri.Controls.Add(new Label { Text = "TB. Luwes", Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(28, 32) });
            kiri.Controls.Add(new Label { Text = "Sistem inventori gudang", ForeColor = Ui.Garis, AutoSize = true, Location = new Point(32, 74) });
            kiri.Controls.Add(new PictureBox { Image = GambarBarang.Ilustrasi("kuli"), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(10, 170, 300, 226) });
            Controls.Add(kiri);

            // Kanan: isian
            Controls.Add(new Label { Text = "Masuk", Font = Ui.Judul, AutoSize = true, Location = new Point(368, 56) });
            Controls.Add(new Label { Text = "ID", AutoSize = true, Location = new Point(370, 104) });
            txtId.SetBounds(372, 124, 300, 24);
            Controls.Add(txtId);
            Controls.Add(new Label { Text = "Sandi", AutoSize = true, Location = new Point(370, 162) });
            txtSandi.SetBounds(372, 182, 300, 24);
            Controls.Add(txtSandi);
            var chkLihat = new CheckBox { Text = "Lihat sandi", AutoSize = true, Location = new Point(372, 212) };
            chkLihat.CheckedChanged += (s, e) => txtSandi.UseSystemPasswordChar = !chkLihat.Checked;
            Controls.Add(chkLihat);
            lblGalat.SetBounds(370, 244, 310, 36);
            Controls.Add(lblGalat);
            AcceptButton = Ui.Tombol(this, "Masuk", 372, 288, (s, e) => Masuk(), true);
            CancelButton = Ui.Tombol(this, "Keluar", 482, 288, (s, e) => Close());
        }

        private void Masuk()
        {
            try
            {
                using (var db = new Db()) Akun.Masuk(db, txtId.Text.Trim(), txtSandi.Text);
                DialogResult = DialogResult.OK;   // menutup form
            }
            catch (Exception ex)
            {
                lblGalat.Text = Galat.Pesan(ex) + (IsKeyLocked(Keys.CapsLock) ? " Caps Lock sedang menyala." : "");
                txtSandi.Clear();
                txtSandi.Focus();
            }
        }
    }
}
