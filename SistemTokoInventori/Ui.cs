using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Warna, huruf, format angka, dan gaya kontrol yang dipakai semua form
    public static class Ui
    {
        public static readonly Color Aksen  = Color.FromArgb(31, 111, 235);
        public static readonly Color Gelap  = Color.FromArgb(31, 41, 55);
        public static readonly Color Latar  = Color.FromArgb(245, 246, 248);
        public static readonly Color Teks   = Color.FromArgb(28, 33, 40);
        public static readonly Color Redup  = Color.FromArgb(96, 104, 116);
        public static readonly Color Garis  = Color.FromArgb(200, 206, 214);
        public static readonly Color Pilih  = Color.FromArgb(214, 230, 250);
        public static readonly Color Bahaya = Color.FromArgb(180, 35, 24);

        public static readonly Font Biasa = new Font("Segoe UI", 9F);
        public static readonly Font Tebal = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font Judul = new Font("Segoe UI", 14F, FontStyle.Bold);

        private static readonly CultureInfo Indonesia = new CultureInfo("id-ID");

        // Tanggal di database selalu 2026-12-31 14:30, apa pun bahasa Windows-nya. Di Windows Indonesia jam biasanya ditulis 14.30.
        public static string Waktu(DateTime t) { return t.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); }
        public static DateTime Waktu(string t) { return DateTime.ParseExact(t, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); }
        public static string Rp(decimal v) { return "Rp " + v.ToString("#,##0", Indonesia); }
        public static string Angka(object v) { return Convert.ToDecimal(v).ToString("#,##0.##", Indonesia); }

        // Header gelap dengan judul, keterangan, dan ilustrasi di kanan
        public static void Header(Form f, string judul, string ket, string ilustrasi)
        {
            f.Font = Biasa;
            f.BackColor = Latar;
            f.StartPosition = FormStartPosition.CenterParent;
            var p = new Panel { Width = f.ClientSize.Width, Height = 64, Dock = DockStyle.Top, BackColor = Gelap };
            p.Controls.Add(new Label { Text = judul, Font = Judul, ForeColor = Color.White, AutoSize = true, Location = new Point(16, 10) });
            p.Controls.Add(new Label { Text = ket, ForeColor = Garis, AutoSize = true, Location = new Point(18, 38) });
            p.Controls.Add(new PictureBox
            {
                Image = GambarBarang.Ilustrasi(ilustrasi), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(84, 56),
                Location = new Point(p.Width - 100, 4), Anchor = AnchorStyles.Top | AnchorStyles.Right
            });
            f.Controls.Add(p);
        }

        public static Button Tombol(Control induk, string teks, int x, int y, EventHandler klik, bool utama = false)
        {
            var b = new Button
            {
                Text = teks, Location = new Point(x, y), Size = new Size(100, 32), Font = Tebal, FlatStyle = FlatStyle.Flat,
                BackColor = utama ? Aksen : Color.White, ForeColor = utama ? Color.White : Teks, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = utama ? Aksen : Garis;
            b.Click += klik;
            induk.Controls.Add(b);
            return b;
        }

        public static void Tabel(DataGridView g)
        {
            g.ReadOnly = true;
            g.MultiSelect = g.RowHeadersVisible = g.AllowUserToAddRows = g.AllowUserToResizeRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.GridColor = Garis;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.Font = Tebal;
            g.ColumnHeadersHeight = 34;
            g.RowTemplate.Height = 32;
            g.DefaultCellStyle.SelectionBackColor = Pilih;
            g.DefaultCellStyle.SelectionForeColor = Teks;
            g.DefaultCellStyle.FormatProvider = Indonesia;
        }

        public static bool Yakin(string pertanyaan)
        {
            return MessageBox.Show(pertanyaan, "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
    }
}
