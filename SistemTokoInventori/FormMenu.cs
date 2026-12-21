using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormMenu : Form
    {
        public FormMenu()
        {
            Text = "TB. Luwes — Sistem Toko Bangunan";
            ClientSize = new Size(380, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "TB. Luwes", "Sistem Toko Bangunan — UTS Pemrograman Lanjut");

            string[] judul = { "Pelanggan", "Supplier", "Barang", "Penjualan", "Detail Penjualan" };
            int y = 84;
            foreach (var j in judul)
            {
                var b = new Button
                {
                    Text = j, Location = new Point(24, y), Width = ClientSize.Width - 48, Height = 46,
                    TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Ui.Teks,
                    BackColor = Color.White, Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderColor = Color.FromArgb(180, 188, 198);
                var nama = j;
                b.Click += (s, e) => Buka(nama);
                Controls.Add(b);
                y += 56;
            }
        }

        private void Buka(string menu)
        {
            Form f = null;
            if (menu == "Pelanggan") f = new FormPelanggan();
            if (menu == "Supplier") f = new FormSupplier();
            if (menu == "Barang") f = new FormItem();
            if (menu == "Penjualan") f = new FormTransaksi();
            if (menu == "Detail Penjualan") f = new FormDetailTransaksi();
            if (f == null) return;
            try
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membuka form:\n" + ex.Message, "Error");
            }
            finally
            {
                f.Dispose();
            }
        }
    }
}
