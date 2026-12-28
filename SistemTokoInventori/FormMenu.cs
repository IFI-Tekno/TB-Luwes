using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormMenu : Form
    {
        // Lima menu tetap sama; tiap tombol kini menampilkan ringkasan data asli dari Toko.db
        private readonly string[] judul = { "Pelanggan", "Supplier", "Barang", "Penjualan", "Detail Penjualan" };
        private readonly string[] ringkas = new string[5];
        private readonly string[] peringatan = new string[5];
        private readonly Button[] tombol = new Button[5];

        public FormMenu()
        {
            Text = "TB. Luwes — Sistem Toko Bangunan";
            ClientSize = new Size(400, 576);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            KeyPreview = true;

            var header = Ui.Header(this, "TB. Luwes", "Sistem Toko Bangunan", Gambar.Kuli, 120);
            header.Controls.Add(new Label
            {
                Text = "UTS Pemrograman Lanjut", Font = Ui.Kecil, ForeColor = Color.FromArgb(160, 170, 184),
                AutoSize = true, Location = new Point(18, 86), UseMnemonic = false
            });

            int y = 140;
            for (int i = 0; i < judul.Length; i++)
            {
                int n = i;
                var b = new Button
                {
                    Text = "", Location = new Point(24, y), Width = ClientSize.Width - 48, Height = 64,
                    FlatStyle = FlatStyle.Flat, BackColor = Color.White, Cursor = Cursors.Hand,
                    AccessibleName = judul[i], TabIndex = i
                };
                b.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 214);
                b.FlatAppearance.MouseOverBackColor = Ui.Hover;
                b.FlatAppearance.MouseDownBackColor = Ui.Terpilih;
                b.MouseEnter += (s, e) => b.FlatAppearance.BorderColor = Ui.Aksen;
                b.MouseLeave += (s, e) => b.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 214);
                b.GotFocus += (s, e) => b.FlatAppearance.BorderColor = Ui.Aksen;
                b.LostFocus += (s, e) => b.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 214);
                b.Paint += (s, e) => GambarTombol(e.Graphics, b, n);
                b.Click += (s, e) => Buka(judul[n]);
                Controls.Add(b);
                tombol[i] = b;
                y += 74;
            }

            Controls.Add(new Label
            {
                Text = "Tekan 1–5 untuk membuka menu", AutoSize = true, ForeColor = Ui.Redup, Font = Ui.Kecil,
                Location = new Point(24, y + 6)
            });

            KeyDown += (s, e) =>
            {
                int k = -1;
                if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D5) k = e.KeyCode - Keys.D1;
                if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad5) k = e.KeyCode - Keys.NumPad1;
                if (k >= 0) { Buka(judul[k]); e.SuppressKeyPress = true; }
            };

            MuatRingkasan();
        }

        // Nomor pintasan, nama menu, lalu ringkasan; peringatan stok tampil kuning tua bila ada
        private void GambarTombol(Graphics g, Button b, int i)
        {
            var chip = new Rectangle(14, (b.Height - 26) / 2, 26, 26);
            using (var path = Ui.Bulat(chip, 4))
            using (var isi = new SolidBrush(Color.FromArgb(238, 240, 244)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillPath(isi, path);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
            }
            TextRenderer.DrawText(g, (i + 1).ToString(), Ui.Tebal, chip, Ui.Redup,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            var fJudul = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            TextRenderer.DrawText(g, judul[i], fJudul, new Point(54, 12), Ui.Teks, TextFormatFlags.NoPrefix);
            fJudul.Dispose();

            string sub = ringkas[i] ?? "";
            TextRenderer.DrawText(g, sub, Ui.Dasar, new Point(55, 35), Ui.Redup, TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(peringatan[i]))
            {
                int x = 55 + TextRenderer.MeasureText(g, sub, Ui.Dasar, Size.Empty, TextFormatFlags.NoPadding).Width + 6;
                TextRenderer.DrawText(g, "·  " + peringatan[i], Ui.Tebal, new Point(x, 35), Ui.Waspada, TextFormatFlags.NoPrefix);
            }
        }

        private void MuatRingkasan()
        {
            try
            {
                using (var conn = ConnectionManager.Get())
                {
                    Func<string, long> n = q => Convert.ToInt64(ConnectionManager.Skalar(conn, null, q));
                    ringkas[0] = n("SELECT COUNT(*) FROM Pelanggan") + " pelanggan terdaftar";
                    ringkas[1] = n("SELECT COUNT(*) FROM Supplier") + " pemasok";
                    ringkas[2] = n("SELECT COUNT(*) FROM Item") + " barang";
                    long restok = n("SELECT COUNT(*) FROM Item WHERE COALESCE(Tipe,'Fisik') NOT IN ('Jasa','NonInventori') AND Stok <= MinStok");
                    peringatan[2] = restok > 0 ? restok + " perlu restok" : null;

                    long nota = n("SELECT COUNT(*) FROM Transaksi");
                    var akhir = ConnectionManager.Skalar(conn, null, "SELECT MAX(Tanggal) FROM Transaksi");
                    DateTime t;
                    ringkas[3] = nota + " nota" + (akhir is string && DateTime.TryParseExact((string)akhir, "yyyy-MM-dd HH:mm",
                        Ui.Id, System.Globalization.DateTimeStyles.None, out t) ? ", terakhir " + t.ToString("d MMM yyyy", Ui.Id) : "");
                    long kurang = n("SELECT COUNT(*) FROM Transaksi WHERE Kembalian < 0");
                    peringatan[3] = kurang > 0 ? kurang + " kurang bayar" : null;

                    long baris = n("SELECT COUNT(*) FROM Detail_Transaksi");
                    decimal omzet = Convert.ToDecimal(ConnectionManager.Skalar(conn, null, "SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi"));
                    ringkas[4] = baris + " baris barang, " + Ui.Rp(omzet);
                }
            }
            catch (Exception ex)
            {
                for (int i = 0; i < 5; i++) ringkas[i] = "";
                ringkas[0] = "Database tidak bisa dibaca: " + ex.Message;
            }
            foreach (var b in tombol) if (b != null) b.Invalidate();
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
                MessageBox.Show("Gagal membuka form:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                f.Dispose();
                MuatRingkasan();   // angka di menu ikut berubah setelah data diubah
            }
        }
    }
}
