using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Helper tampilan: satu warna aksen, header gelap, tombol flat.
    // Layout presisi lewat Field() — label rata kiri, input rata kanan, tinggi konsisten.
    public static class Ui
    {
        public static readonly Color Aksen    = Color.FromArgb(31, 111, 235);
        public static readonly Color HeaderBg = Color.FromArgb(31, 41, 55);
        public static readonly Color Latar    = Color.FromArgb(245, 246, 248);
        public static readonly Color Teks     = Color.FromArgb(28, 33, 40);
        public static readonly Color Redup    = Color.FromArgb(110, 118, 130);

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
                ForeColor = Color.FromArgb(200, 208, 218), AutoSize = true, Location = new Point(18, 36)
            });
            f.Controls.Add(p);
            return p;
        }

        public static void Tombol(Button b, bool primary = false)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            if (primary)
            {
                b.BackColor = Aksen; b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Aksen;
            }
            else
            {
                b.BackColor = Color.White; b.ForeColor = Teks;
                b.FlatAppearance.BorderColor = Color.FromArgb(180, 188, 198);
            }
        }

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
            g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            g.AllowUserToResizeRows = false;
        }

        // Label + input sejajar presisi: label rata kiri, input rata kanan.
        public static Label Field(Form f, string teks, int x, int y, int labelW = 110)
        {
            var l = new Label
            {
                Text = teks, Location = new Point(x, y + 4), AutoSize = false,
                Size = new Size(labelW, 22), ForeColor = Teks, TextAlign = ContentAlignment.MiddleLeft
            };
            f.Controls.Add(l);
            return l;
        }

        public static TextBox Txt(Form f, string label, int x, int y, int w, string nilai = "")
        {
            Field(f, label, x, y);
            var t = new TextBox { Location = new Point(x + 110, y), Width = w, Height = 26, Text = nilai };
            f.Controls.Add(t);
            return t;
        }

        public static NumericUpDown Num(Form f, string label, int x, int y, int w, decimal nilai = 0, int desimal = 0)
        {
            Field(f, label, x, y);
            var n = new NumericUpDown
            {
                Location = new Point(x + 110, y), Width = w, DecimalPlaces = desimal,
                Maximum = 999999999, Minimum = -999999999, Value = nilai
            };
            f.Controls.Add(n);
            return n;
        }

        public static ComboBox Cbo(Form f, string label, int x, int y, int w)
        {
            Field(f, label, x, y);
            var c = new ComboBox { Location = new Point(x + 110, y), Width = w, DropDownStyle = ComboBoxStyle.DropDownList };
            f.Controls.Add(c);
            return c;
        }

        // Tombol Simpan/Batal di kanan bawah dengan jarak konsisten
        public static void TombolAksi(Form f, Button simpan, Button batal, int y)
        {
            simpan.Size = new Size(120, 36);
            batal.Size = new Size(120, 36);
            simpan.Location = new Point(f.ClientSize.Width - 264, y);
            batal.Location = new Point(f.ClientSize.Width - 132, y);
            Tombol(simpan, true);
            Tombol(batal);
            f.Controls.Add(simpan);
            f.Controls.Add(batal);
        }
    }
}
