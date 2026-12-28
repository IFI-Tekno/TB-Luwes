using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Helper tampilan untuk semua form.
    // Arah desain: aplikasi kasir & stok toko bangunan untuk penjaga toko.
    // Tenang dan jelas: satu warna aksen (biru) hanya untuk aksi utama dan kolom yang sedang diisi,
    // merah/kuning hanya untuk keadaan nyata (stok habis/menipis, kurang bayar, gagal).
    // Motif khas: kode barang tampil sebagai label rak (kertas krem), nomor transaksi sebagai nomor nota (#0001).
    public static class Ui
    {
        public static readonly Color Aksen      = Color.FromArgb(31, 111, 235);
        public static readonly Color AksenHover = Color.FromArgb(24, 94, 204);
        public static readonly Color AksenTekan = Color.FromArgb(18, 76, 168);
        public static readonly Color HeaderBg   = Color.FromArgb(31, 41, 55);
        public static readonly Color Latar      = Color.FromArgb(245, 246, 248);
        public static readonly Color Teks       = Color.FromArgb(28, 33, 40);
        public static readonly Color Redup      = Color.FromArgb(96, 104, 116);
        public static readonly Color Garis      = Color.FromArgb(214, 219, 226);
        public static readonly Color Hover      = Color.FromArgb(241, 245, 251);
        public static readonly Color Terpilih   = Color.FromArgb(214, 230, 250);
        public static readonly Color Bahaya     = Color.FromArgb(180, 35, 24);
        public static readonly Color BahayaBg   = Color.FromArgb(253, 236, 234);
        public static readonly Color Waspada    = Color.FromArgb(146, 64, 14);
        public static readonly Color WaspadaBg  = Color.FromArgb(254, 243, 199);
        public static readonly Color Sukses     = Color.FromArgb(21, 128, 61);
        public static readonly Color Kertas     = Color.FromArgb(241, 232, 211);
        public static readonly Color KertasTepi = Color.FromArgb(200, 182, 143);
        public static readonly Color KertasTeks = Color.FromArgb(84, 62, 28);

        public static readonly CultureInfo Id = new CultureInfo("id-ID");
        public static readonly Font Dasar = new Font("Segoe UI", 9F);
        public static readonly Font Tebal = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font Kecil = new Font("Segoe UI", 8.25F);
        public static readonly Font Kode  = new Font("Consolas", 8.5F, FontStyle.Bold);
        public const string FormatRp = "\"Rp \"#,##0";

        public static string Rp(decimal v) { return v.ToString(FormatRp, Id); }
        public static string Nota(object id) { return "#" + Convert.ToInt64(id).ToString("0000"); }
        public static string Angka(object v) { return Convert.ToDecimal(v).ToString("#,##0.##", Id); }

        // ---------- Header ----------
        // Header gelap; gambar (opsional) berupa ilustrasi kecil di kanan sesuai menunya
        public static Panel Header(Form f, string judul, string sub, Gambar? gambar = null, int tinggi = 64)
        {
            f.Font = Dasar;
            var p = new Panel { Width = f.ClientSize.Width, Height = tinggi, Dock = DockStyle.Top, BackColor = HeaderBg };
            if (gambar.HasValue)
            {
                var bk = Ilustrasi.Bingkai(gambar.Value);
                int h = tinggi - 10, w = (int)(h * bk.Width / bk.Height);
                p.Controls.Add(new Ilustrasi(gambar.Value)
                {
                    Size = new Size(w, h), Location = new Point(f.ClientSize.Width - w - 16, 5),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                });
            }
            p.Controls.Add(new Label
            {
                Text = judul, Font = new Font("Segoe UI", 14, FontStyle.Bold), UseMnemonic = false,
                ForeColor = Color.White, AutoSize = true, Location = new Point(16, 10 + (tinggi - 64) / 2)
            });
            p.Controls.Add(new Label
            {
                Text = sub, Font = Dasar, UseMnemonic = false,
                ForeColor = Color.FromArgb(200, 208, 218), AutoSize = true, Location = new Point(18, 38 + (tinggi - 64) / 2)
            });
            f.Controls.Add(p);
            return p;
        }

        // ---------- Tombol ----------
        public static void Tombol(Button b, bool primary = false)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.Font = Tebal;
            b.Cursor = Cursors.Hand;
            b.UseMnemonic = false;
            if (primary)
            {
                b.BackColor = Aksen; b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Aksen;
                b.FlatAppearance.MouseOverBackColor = AksenHover;
                b.FlatAppearance.MouseDownBackColor = AksenTekan;
            }
            else
            {
                b.BackColor = Color.White; b.ForeColor = Teks;
                b.FlatAppearance.BorderColor = Color.FromArgb(180, 188, 198);
                b.FlatAppearance.MouseOverBackColor = Hover;
                b.FlatAppearance.MouseDownBackColor = Terpilih;
            }
            // Tombol nonaktif tampil abu netral, bukan warna aksen yang dipudarkan
            var warnaAsli = b.BackColor; var tepiAsli = b.FlatAppearance.BorderColor;
            b.EnabledChanged += (s, e) =>
            {
                b.BackColor = b.Enabled ? warnaAsli : Color.FromArgb(236, 238, 241);
                b.FlatAppearance.BorderColor = b.Enabled ? tepiAsli : Garis;
                b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
            };
        }

        // Tombol Hapus: netral, berubah merah saat disorot supaya jelas aksinya merusak data
        public static void TombolHapus(Button b)
        {
            Tombol(b);
            b.FlatAppearance.MouseOverBackColor = BahayaBg;
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(250, 214, 210);
            b.MouseEnter += (s, e) => { if (b.Enabled) b.ForeColor = Bahaya; };
            b.MouseLeave += (s, e) => b.ForeColor = Teks;
        }

        // ---------- Tabel ----------
        public static void Tabel(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.RowHeadersVisible = false;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.BackgroundColor = Color.White;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.FromArgb(232, 235, 239);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 34;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 240, 244);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Teks;
            g.ColumnHeadersDefaultCellStyle.Font = Tebal;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(238, 240, 244);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.DefaultCellStyle.Font = Dasar;
            g.DefaultCellStyle.ForeColor = Teks;
            g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.DefaultCellStyle.SelectionBackColor = Terpilih;
            g.DefaultCellStyle.SelectionForeColor = Teks;
            g.RowTemplate.Height = 32;
            g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

            // Baris yang ditunjuk mouse ikut tersorot, jadi jelas baris mana yang akan dibuka saat klik dua kali
            g.CellMouseEnter += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < g.Rows.Count) g.Rows[e.RowIndex].DefaultCellStyle.BackColor = Hover;
            };
            g.CellMouseLeave += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < g.Rows.Count) g.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.Empty;
            };
            // Klik kanan memilih baris di bawah mouse sebelum menu konteks muncul
            g.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                {
                    g.ClearSelection();
                    g.Rows[e.RowIndex].Selected = true;
                    g.CurrentCell = g.Rows[e.RowIndex].Cells[FirstVisible(g)];
                }
            };
        }

        static int FirstVisible(DataGridView g)
        {
            foreach (DataGridViewColumn c in g.Columns) if (c.Visible) return c.Index;
            return 0;
        }

        // Atur satu kolom: judul, format, perataan, lebar relatif. Dipanggil saat DataBindingComplete.
        public static void Kolom(DataGridView g, string nama, string judul, string format = null,
                                 bool kanan = false, float lebar = 100, bool tampil = true)
        {
            if (!g.Columns.Contains(nama)) return;
            var c = g.Columns[nama];
            c.HeaderText = judul;
            c.Visible = tampil;
            c.FillWeight = lebar;
            c.SortMode = DataGridViewColumnSortMode.Automatic;
            if (format != null) { c.DefaultCellStyle.Format = format; c.DefaultCellStyle.FormatProvider = Id; }
            if (kanan)
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        public static void Rapikan(DataGridView g)
        {
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        // Motif label rak: kode barang digambar seperti label kertas di rak toko
        public static void LabelRak(DataGridView g, string kolom)
        {
            g.CellPainting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].Name != kolom) return;
                LatarSel(g, e);
                string t = Convert.ToString(e.Value);
                if (t != "")
                {
                    var ukuran = TextRenderer.MeasureText(t, Kode);
                    var r = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 20) / 2,
                                          Math.Min(ukuran.Width + 6, e.CellBounds.Width - 10), 20);
                    GambarLabel(e.Graphics, r, t);
                }
                e.Handled = true;
            };
        }

        // Latar sel yang digambar sendiri: ikut warna baris terpilih / disorot, plus garis pemisah bawah
        public static void LatarSel(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            bool pilih = (e.State & DataGridViewElementStates.Selected) != 0 || g.Rows[e.RowIndex].Selected;
            using (var b = new SolidBrush(pilih ? e.CellStyle.SelectionBackColor : e.CellStyle.BackColor))
                e.Graphics.FillRectangle(b, e.CellBounds);
            using (var p = new Pen(Color.FromArgb(232, 235, 239)))
                e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
        }

        public static void GambarLabel(Graphics gr, Rectangle r, string t)
        {
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Bulat(r, 3))
            using (var isi = new SolidBrush(Kertas))
            using (var tepi = new Pen(KertasTepi))
            {
                gr.FillPath(isi, path);
                gr.DrawPath(tepi, path);
            }
            gr.SmoothingMode = SmoothingMode.Default;
            TextRenderer.DrawText(gr, t, Kode, r, KertasTeks,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        // Badge status kecil (Habis/Menipis) di sebelah angka. Hanya untuk keadaan nyata.
        public static void Badge(Graphics gr, int x, Rectangle sel, string t, Color isi, Color teks)
        {
            var uk = TextRenderer.MeasureText(t, Kecil);
            var r = new Rectangle(x, sel.Y + (sel.Height - 18) / 2, uk.Width + 6, 18);
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Bulat(r, 9)) using (var b = new SolidBrush(isi)) gr.FillPath(b, path);
            gr.SmoothingMode = SmoothingMode.Default;
            TextRenderer.DrawText(gr, t, Kecil, r, teks,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        public static GraphicsPath Bulat(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Keadaan kosong: gambar gerobak kosong, penyebab, dan satu langkah berikutnya
        public static Label Kosong(DataGridView g)
        {
            var l = new LabelKosong
            {
                AutoSize = false, TextAlign = ContentAlignment.BottomCenter, ForeColor = Redup,
                BackColor = Color.White, Font = Dasar, Visible = false, UseMnemonic = false,
                Location = new Point(1, g.ColumnHeadersHeight + 1), Size = new Size(g.Width - 4, 170),
                Padding = new Padding(12, 0, 12, 18)
            };
            g.Controls.Add(l);
            return l;
        }

        class LabelKosong : Label
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                Ilustrasi.Lukis(e.Graphics, Gambar.Gerobak, new Rectangle((Width - 150) / 2, 14, 150, 100));
                base.OnPaint(e);
            }
        }

        public static void Pilih(DataGridView g, string kolomId, long id)
        {
            if (id <= 0) return;
            foreach (DataGridViewRow r in g.Rows)
            {
                if (r.Cells[kolomId].Value != null && Convert.ToInt64(r.Cells[kolomId].Value) == id)
                {
                    g.ClearSelection();
                    r.Selected = true;
                    g.CurrentCell = r.Cells[FirstVisible(g)];
                    if (!r.Displayed) g.FirstDisplayedScrollingRowIndex = r.Index;
                    return;
                }
            }
        }

        // ---------- Pola form list: pintasan keyboard, menu klik kanan, tombol ikut pilihan ----------
        public static void PolaList(Form f, DataGridView g, TextBox cari, Button tambah, Button ubah, Button hapus)
        {
            f.KeyPreview = true;
            f.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.N) { tambah.PerformClick(); e.SuppressKeyPress = true; }
                else if (e.Control && e.KeyCode == Keys.F) { cari.Focus(); cari.SelectAll(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.F2 && ubah.Enabled) { ubah.PerformClick(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Enter && g.Focused && ubah.Enabled) { ubah.PerformClick(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Delete && g.Focused && hapus.Enabled) { hapus.PerformClick(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down && cari.Focused && g.Rows.Count > 0) { g.Focus(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Escape)
                {
                    if (cari.Text != "") cari.Clear(); else f.Close();
                    e.SuppressKeyPress = true;
                }
            };

            // DataGridView menangkap Enter sendiri (pindah ke baris berikutnya) sebelum KeyDown form.
            // Tandai Enter sebagai input biasa supaya diteruskan ke pintasan di atas (Enter = Ubah).
            g.PreviewKeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) e.IsInputKey = true; };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Tambah baru\tCtrl+N", null, (s, e) => tambah.PerformClick());
            var mUbah = menu.Items.Add("Ubah\tEnter", null, (s, e) => ubah.PerformClick());
            menu.Items.Add(new ToolStripSeparator());
            var mHapus = menu.Items.Add("Hapus\tDel", null, (s, e) => hapus.PerformClick());
            mHapus.ForeColor = Bahaya;
            menu.Opening += (s, e) => { mUbah.Enabled = ubah.Enabled; mHapus.Enabled = hapus.Enabled; };
            g.ContextMenuStrip = menu;

            EventHandler sinkron = (s, e) => { ubah.Enabled = hapus.Enabled = g.SelectedRows.Count > 0; };
            g.SelectionChanged += sinkron;
            g.DataBindingComplete += (s, e) => sinkron(s, e);
        }

        // ---------- Status bar dengan kabar singkat setelah aksi ----------
        public class StatusBar
        {
            public ToolStripStatusLabel Info, Kabar;
            Timer t;

            public void Lapor(string teks, bool ok = true)
            {
                Kabar.Text = teks;
                Kabar.ForeColor = ok ? Sukses : Bahaya;
                t.Stop(); t.Start();
            }

            public StatusBar(Form f, string pintasan)
            {
                var s = new StatusStrip { BackColor = Color.White, SizingGrip = false, Font = Dasar };
                Info = new ToolStripStatusLabel { Text = "0 data", ForeColor = Teks };
                Kabar = new ToolStripStatusLabel { Text = "", Font = Tebal, Margin = new Padding(12, 3, 0, 2) };
                var jarak = new ToolStripStatusLabel { Spring = true };
                var hint = new ToolStripStatusLabel { Text = pintasan, ForeColor = Redup };
                s.Items.AddRange(new ToolStripItem[] { Info, Kabar, jarak, hint });
                f.Controls.Add(s);
                t = new Timer { Interval = 5000 };
                t.Tick += (o, e) => { t.Stop(); Kabar.Text = ""; };
                f.FormClosed += (o, e) => { t.Stop(); t.Dispose(); };
            }
        }

        public const string PintasanList = "Ctrl+N tambah  ·  Enter ubah  ·  Del hapus  ·  Ctrl+F cari  ·  Esc tutup";

        // ---------- Form entri ----------
        // Label + input sejajar: label rata kiri, input mulai di x+110, tinggi konsisten.
        public static Label Field(Form f, string teks, int x, int y, int labelW = 110)
        {
            var l = new Label
            {
                Text = teks, Location = new Point(x, y), AutoSize = false, UseMnemonic = false,
                Size = new Size(labelW, 24), ForeColor = Teks, TextAlign = ContentAlignment.MiddleLeft
            };
            f.Controls.Add(l);
            return l;
        }

        // Kolom yang sedang diisi: labelnya ikut biru tebal supaya mata tidak tersesat di form panjang
        static void Sorot(Control input, Label label)
        {
            input.Tag = label;
            input.Enter += (s, e) => { label.ForeColor = Aksen; label.Font = Tebal; };
            input.Leave += (s, e) => { label.ForeColor = Teks; label.Font = Dasar; };
        }

        public static TextBox Txt(Form f, string label, int x, int y, int w, string nilai = "")
        {
            var l = Field(f, label, x, y);
            var t = new TextBox { Location = new Point(x + 110, y), Width = w, Text = nilai };
            f.Controls.Add(t);
            Sorot(t, l);
            return t;
        }

        public static NumericUpDown Num(Form f, string label, int x, int y, int w, decimal nilai = 0, int desimal = 0, bool uang = false)
        {
            var l = Field(f, label, x, y);
            var n = new NumericUpDown
            {
                Location = new Point(x + 110, y), Width = w, DecimalPlaces = desimal,
                Maximum = 999999999, Minimum = 0, Value = nilai, ThousandsSeparator = uang || desimal == 0
            };
            // Saat diklik/difokus seluruh angka terpilih, jadi langsung bisa diketik ulang
            n.Enter += (s, e) => n.BeginInvoke((Action)(() => n.Select(0, n.Text.Length)));
            f.Controls.Add(n);
            Sorot(n, l);
            return n;
        }

        public static ComboBox Cbo(Form f, string label, int x, int y, int w)
        {
            var l = Field(f, label, x, y);
            var c = new ComboBox { Location = new Point(x + 110, y), Width = w, DropDownStyle = ComboBoxStyle.DropDownList };
            f.Controls.Add(c);
            Sorot(c, l);
            return c;
        }

        // Teks bantu di bawah input (hasil hitungan langsung, saldo, sisa stok)
        public static Label Hint(Form f, int x, int y, int w = 320)
        {
            var l = new Label
            {
                Location = new Point(x + 110, y), AutoSize = false, Size = new Size(w, 18),
                ForeColor = Redup, Font = Kecil, UseMnemonic = false
            };
            f.Controls.Add(l);
            return l;
        }

        // Judul bagian + garis tipis, pengganti kotak di dalam kotak
        public static void Bagian(Form f, string teks, int y)
        {
            f.Controls.Add(new Label
            {
                Text = teks, Location = new Point(24, y), AutoSize = true, Font = Tebal, ForeColor = Redup, UseMnemonic = false
            });
            f.Controls.Add(new Panel
            {
                Location = new Point(24, y + 22), Size = new Size(f.ClientSize.Width - 48, 1), BackColor = Garis
            });
        }

        // Placeholder abu di TextBox kosong (Windows). Diabaikan diam-diam di sistem lain.
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        public static void Petunjuk(TextBox t, string teks)
        {
            EventHandler pasang = (s, e) => { try { SendMessage(t.Handle, 0x1501, (IntPtr)1, teks); } catch { } };
            if (t.IsHandleCreated) pasang(t, EventArgs.Empty); else t.HandleCreated += pasang;
        }

        public static ErrorProvider Galat(Form f)
        {
            var e = new ErrorProvider(f) { BlinkStyle = ErrorBlinkStyle.NeverBlink };
            return e;
        }

        // Tandai kolom yang salah, beri pesan di sebelahnya, dan pindahkan kursor ke sana
        public static bool Salah(ErrorProvider ep, Control c, string pesan)
        {
            ep.SetError(c, pesan);
            ep.SetIconPadding(c, 4);
            c.Focus();
            return false;
        }

        // Tombol Simpan/Batal di kanan bawah; Enter = Simpan, Esc = Batal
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
            f.AcceptButton = simpan;
            f.CancelButton = batal;
            f.Controls.Add(new Label
            {
                Text = "Enter simpan  ·  Esc batal", AutoSize = true, ForeColor = Redup, Font = Kecil,
                Location = new Point(24, y + 10)
            });
        }
    }
}
