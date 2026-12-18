using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    // Poles tampilan ringan: satu tempat, dipakai semua form.
    // Prinsip: satu warna aksen, header sebagai penanda hierarki, tanpa ornamen palsu.
    public static class Ui
    {
        public static readonly Color Aksen   = Color.FromArgb(31, 111, 235);  // biru (sama seperti sekarang)
        public static readonly Color HeaderBg = Color.FromArgb(31, 41, 55);   // biru gelap untuk bar judul
        public static readonly Color Latar   = Color.FromArgb(245, 246, 248);
        public static readonly Color Teks    = Color.FromArgb(28, 33, 40);
        public static readonly Color Redup   = Color.FromArgb(110, 118, 130);

        // Bar judul di dalam form (bukan titlebar Windows)
        public static Panel Header(Form f, string judul, string sub)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = HeaderBg };
            p.Controls.Add(new Label
            {
                Text = judul, Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White, AutoSize = true, Location = new Point(16, 10)
            });
            p.Controls.Add(new Label
            {
                Text = sub, Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(200, 208, 218), AutoSize = true, Location = new Point(18, 38)
            });
            f.Controls.Add(p);
            return p;
        }

        // Tombol: FlatStyle + warna sesuai peran (primary = aksen, lainnya netral)
        public static void Tombol(Button b, bool primary = false)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            if (primary)
            {
                b.BackColor = Aksen;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Aksen;
            }
            else
            {
                b.BackColor = Color.White;
                b.ForeColor = Teks;
                b.FlatAppearance.BorderColor = Color.FromArgb(180, 188, 198);
            }
        }

        // DataGridView: baris penuh, tanpa row-header, kolom rapi
        public static void Tabel(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.RowHeadersVisible = false;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.BackgroundColor = Color.White;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 240, 244);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Teks;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 230, 250);
            g.DefaultCellStyle.SelectionForeColor = Teks;
        }

        // Tombol menu besar (FormMenu): teks utama + keterangan kecil
        public static Button MenuBesar(string judul, string ket)
        {
            var b = new Button
            {
                Height = 56,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Teks,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(180, 188, 198);
            b.Text = judul + "   —   " + ket;
            return b;
        }
    }
}
