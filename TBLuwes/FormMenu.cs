using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    public class FormMenu : Form
    {
        public FormMenu()
        {
            Text = "TB. Luwes";
            ClientSize = new Size(360, 420);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "TB. Luwes", "Sistem kasir toko bangunan — 3 database SQLite");

            int y = 88;
            var btnBarang = Ui.MenuBesar("Barang", "kelola stok & harga");
            var btnSupplier = Ui.MenuBesar("Supplier", "data pemasok");
            var btnKasir = Ui.MenuBesar("Kasir", "transaksi penjualan");
            var btnLaporan = Ui.MenuBesar("Laporan", "omzet penjualan");

            var tombol = new[] { btnBarang, btnSupplier, btnKasir, btnLaporan };
            foreach (var b in tombol)
            {
                b.Location = new Point(24, y);
                b.Width = ClientSize.Width - 48;
                Controls.Add(b);
                y += 66;
            }

            btnBarang.Click += (s, e) => Buka(new FormBarang());
            btnSupplier.Click += (s, e) => Buka(new FormSupplier());
            btnKasir.Click += (s, e) => Buka(new FormKasir());
            btnLaporan.Click += (s, e) => Buka(new FormLaporan());
        }

        private void Buka(Form f)
        {
            try
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch (DllNotFoundException)
            {
                // sudah dijelaskan di MessageBox oleh ConnectionManager
            }
            catch (Exception ex)
            {
                MessageBox.Show("Form tidak bisa dibuka:" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                f.Dispose();
            }
        }
    }
}
