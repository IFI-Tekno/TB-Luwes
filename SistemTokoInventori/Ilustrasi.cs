using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Ilustrasi toko bangunan yang digambar langsung dengan GDI+ (tanpa file gambar).
    // Semua gambar dibuat di kanvas 160 x 110 lalu diskalakan ke ukuran kontrol.
    public enum Gambar { Kuli, Pelanggan, Truk, Bata, Nota, Gerobak }

    public class Ilustrasi : Control
    {
        private Gambar jenis;
        public Gambar Jenis { get { return jenis; } set { jenis = value; Invalidate(); } }

        public Ilustrasi(Gambar g)
        {
            jenis = g;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Lukis(e.Graphics, jenis, ClientRectangle);
        }

        // ---------- Palet ----------
        static readonly Color Helm = Color.FromArgb(245, 170, 40), HelmGelap = Color.FromArgb(210, 136, 18);
        static readonly Color Kulit = Color.FromArgb(222, 170, 126), KulitGelap = Color.FromArgb(190, 136, 96);
        static readonly Color Rompi = Color.FromArgb(236, 112, 44), Pantul = Color.FromArgb(238, 238, 224);
        static readonly Color Kaos = Color.FromArgb(46, 66, 102), Celana = Color.FromArgb(62, 70, 86), Sepatu = Color.FromArgb(96, 64, 40);
        static readonly Color Semen = Color.FromArgb(206, 208, 212), SemenGelap = Color.FromArgb(160, 165, 172), Pita = Color.FromArgb(31, 111, 235);
        static readonly Color BataC = Color.FromArgb(192, 92, 60), BataGelap = Color.FromArgb(160, 72, 46), Adukan = Color.FromArgb(232, 220, 204);
        static readonly Color Kayu = Color.FromArgb(150, 106, 62), Ban = Color.FromArgb(38, 42, 50), Logam = Color.FromArgb(120, 132, 148);
        static readonly Color Kertas = Color.FromArgb(252, 250, 244), Garis = Color.FromArgb(196, 200, 208), Rambut = Color.FromArgb(52, 40, 34);

        public static void Lukis(Graphics g, Gambar j, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var simpan = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Hanya bagian kanvas yang berisi gambar (bingkai) yang diskalakan ke kotak tujuan
            var bk = Bingkai(j);
            float skala = Math.Min(r.Width / bk.Width, r.Height / bk.Height);
            g.TranslateTransform(r.X + (r.Width - bk.Width * skala) / 2f, r.Y + (r.Height - bk.Height * skala) / 2f);
            g.ScaleTransform(skala, skala);
            g.TranslateTransform(-bk.X, -bk.Y);
            switch (j)
            {
                case Gambar.Kuli: SakBerdiri(g, 6, 70); Bata(g, 86, 62, 3); Kuli(g, 34, 0); break;
                case Gambar.Pelanggan: Pelanggan(g, 52, 4); break;
                case Gambar.Truk: Truk(g, 8, 26); break;
                case Gambar.Bata: Bata(g, 6, 52, 4); SakBerdiri(g, 106, 56); SakBerdiri(g, 128, 62); break;
                case Gambar.Nota: Nota(g, 46, 6); break;
                case Gambar.Gerobak: Gerobak(g, 22, 40); break;
            }
            g.Restore(simpan);
        }

        // Bagian kanvas 160x110 yang terisi gambar, termasuk bayangan
        public static RectangleF Bingkai(Gambar j)
        {
            switch (j)
            {
                case Gambar.Kuli: return new RectangleF(2, 4, 152, 104);
                case Gambar.Pelanggan: return new RectangleF(48, 6, 72, 102);
                case Gambar.Truk: return new RectangleF(4, 20, 152, 80);
                case Gambar.Bata: return new RectangleF(2, 20, 152, 76);
                case Gambar.Nota: return new RectangleF(20, 2, 108, 102);
                default: return new RectangleF(18, 40, 122, 68);
            }
        }

        // ---------- Alat bantu ----------
        static void Isi(Graphics g, Color c, GraphicsPath p) { using (var b = new SolidBrush(c)) g.FillPath(b, p); }
        static void Kotak(Graphics g, Color c, float x, float y, float w, float h, float rad = 0)
        {
            using (var b = new SolidBrush(c))
            {
                if (rad <= 0) { g.FillRectangle(b, x, y, w, h); return; }
                using (var p = Bulat(x, y, w, h, rad)) g.FillPath(b, p);
            }
        }
        static void Elips(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h); }
        static void Garis2(Graphics g, Color c, float tebal, float x1, float y1, float x2, float y2)
        {
            using (var p = new Pen(c, tebal) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, x1, y1, x2, y2);
        }
        static void Poli(Graphics g, Color c, params PointF[] t) { using (var b = new SolidBrush(c)) g.FillPolygon(b, t); }
        static PointF P(float x, float y) { return new PointF(x, y); }
        static GraphicsPath Bulat(float x, float y, float w, float h, float rad)
        {
            var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        // Helm proyek: kubah + lis depan
        static void HelmProyek(Graphics g, float cx, float y, float lebar)
        {
            using (var p = new GraphicsPath())
            {
                p.AddArc(cx - lebar / 2, y, lebar, lebar * 0.9f, 180, 180);
                p.CloseFigure();
                Isi(g, Helm, p);
            }
            Kotak(g, HelmGelap, cx - lebar / 2 - 3, y + lebar * 0.42f, lebar + 6, 3.5f, 1.5f);
            Kotak(g, HelmGelap, cx - 1.5f, y + 1, 3, lebar * 0.42f);
        }

        // ---------- Kuli memanggul sak semen ----------
        static void Kuli(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x + 2, y + 100, 46, 6);
            // kaki & sepatu
            Kotak(g, Celana, x + 12, y + 70, 9, 30, 3);
            Kotak(g, Celana, x + 25, y + 70, 9, 30, 3);
            Kotak(g, Sepatu, x + 9, y + 97, 14, 6, 3);
            Kotak(g, Sepatu, x + 24, y + 97, 14, 6, 3);
            // lengan kanan (menggantung)
            Kotak(g, Kaos, x + 37, y + 42, 9, 20, 4);
            Elips(g, Kulit, x + 37, y + 59, 9, 9);
            // badan: kaos + rompi + pita pantul
            Kotak(g, Kaos, x + 8, y + 38, 32, 36, 7);
            Kotak(g, Rompi, x + 9, y + 40, 12, 32, 5);
            Kotak(g, Rompi, x + 27, y + 40, 12, 32, 5);
            Kotak(g, Pantul, x + 9, y + 56, 12, 4);
            Kotak(g, Pantul, x + 27, y + 56, 12, 4);
            Kotak(g, Celana, x + 8, y + 68, 32, 6, 2);
            // leher & kepala
            Kotak(g, KulitGelap, x + 20, y + 30, 8, 10, 2);
            Elips(g, Kulit, x + 14, y + 14, 20, 21);
            Elips(g, Rambut, x + 27, y + 22, 2.4f, 2.4f);     // mata
            Garis2(g, KulitGelap, 1.4f, x + 26, y + 29, x + 30, y + 28.5f); // senyum
            HelmProyek(g, x + 24, y + 8, 24);
            // sak semen di bahu kiri (miring)
            var simpan = g.Save();
            g.TranslateTransform(x + 4, y + 30);
            g.RotateTransform(-14);
            Kotak(g, SemenGelap, -12, -9, 30, 15, 4);
            Kotak(g, Semen, -12, -11, 30, 14, 4);
            Kotak(g, Pita, -2, -11, 7, 14);
            g.Restore(simpan);
            // lengan kiri menahan sak
            Kotak(g, Kaos, x + 4, y + 36, 9, 14, 4);
            Elips(g, Kulit, x + 2, y + 24, 9, 9);
            Kotak(g, Kulit, x + 4, y + 28, 6, 12, 3);
        }

        // ---------- Pelanggan: tukang dengan helm melambai ----------
        static void Pelanggan(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x + 4, y + 100, 52, 6);
            Kotak(g, Celana, x + 18, y + 72, 10, 28, 3);
            Kotak(g, Celana, x + 32, y + 72, 10, 28, 3);
            Kotak(g, Sepatu, x + 15, y + 97, 15, 6, 3);
            Kotak(g, Sepatu, x + 31, y + 97, 15, 6, 3);
            Kotak(g, Kaos, x + 12, y + 40, 36, 36, 8);
            Kotak(g, Kaos, x + 4, y + 44, 10, 24, 5);            // lengan kiri
            Elips(g, Kulit, x + 4, y + 64, 10, 10);
            // lengan kanan terangkat melambai
            var s = g.Save(); g.TranslateTransform(x + 48, y + 46); g.RotateTransform(-140);
            Kotak(g, Kaos, -5, 0, 10, 22, 5); g.Restore(s);
            Elips(g, Kulit, x + 54, y + 22, 11, 11);
            // ikat pinggang dan meteran di pinggang
            Kotak(g, Celana, x + 12, y + 70, 36, 6, 2);
            Kotak(g, Helm, x + 38, y + 68, 9, 9, 2);
            Kotak(g, KulitGelap, x + 25, y + 32, 10, 10, 2);
            Elips(g, Kulit, x + 19, y + 14, 22, 23);
            Elips(g, Rambut, x + 25, y + 23, 2.6f, 2.6f);
            Elips(g, Rambut, x + 33, y + 23, 2.6f, 2.6f);
            using (var p = new Pen(KulitGelap, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(p, x + 25, y + 24, 10, 7, 20, 140);
            HelmProyek(g, x + 30, y + 7, 26);
        }

        // ---------- Truk pemasok membawa bata ----------
        static void Truk(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x + 6, y + 72, 136, 7);
            // bak berisi bata
            for (int baris = 0; baris < 2; baris++)
                for (int i = 0; i < 5; i++)
                {
                    float bx = x + 6 + i * 16 + (baris % 2) * 8, by = y + 22 - baris * 9;
                    if (bx + 15 > x + 90) continue;
                    Kotak(g, BataC, bx, by, 15, 8, 1); Kotak(g, BataGelap, bx, by + 6, 15, 2);
                }
            Kotak(g, Logam, x + 2, y + 30, 92, 24, 3);
            Kotak(g, Color.FromArgb(98, 110, 126), x + 2, y + 30, 92, 5, 2);
            for (int i = 1; i < 4; i++) Kotak(g, Color.FromArgb(98, 110, 126), x + 2 + i * 23, y + 35, 2, 19);
            // kabin
            using (var p = new GraphicsPath())
            {
                p.AddLines(new[] { P(x + 96, y + 54), P(x + 96, y + 14), P(x + 122, y + 14), P(x + 140, y + 34), P(x + 144, y + 36), P(x + 144, y + 54) });
                p.CloseFigure(); Isi(g, Helm, p);
            }
            Poli(g, Color.FromArgb(196, 226, 246), P(x + 102, y + 19), P(x + 120, y + 19), P(x + 133, y + 34), P(x + 102, y + 34));
            Kotak(g, HelmGelap, x + 96, y + 44, 48, 4);
            Kotak(g, Pantul, x + 139, y + 39, 5, 4, 1);
            Kotak(g, Ban, x, y + 52, 146, 6, 2);
            // roda
            foreach (float rx in new[] { x + 24, x + 118 })
            {
                Elips(g, Logam, rx - 12, y + 49, 24, 24);
                Elips(g, Ban, rx - 10.5f, y + 50.5f, 21, 21);
                Elips(g, Logam, rx - 5, y + 56, 10, 10);
            }
        }

        // ---------- Tumpukan bata ----------
        static void Bata(Graphics g, float x, float y, int kolom)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x - 2, y + 37, kolom * 20 + 10, 6);
            for (int baris = 0; baris < 4; baris++)
            {
                int jumlah = kolom - (baris % 2 == 1 || baris == 3 ? 1 : 0);
                for (int i = 0; i < jumlah; i++)
                {
                    float bx = x + i * 20 + (baris % 2) * 10, by = y + 30 - baris * 10;
                    Kotak(g, Adukan, bx - 1, by - 1, 21, 11);
                    Kotak(g, BataC, bx, by, 19, 9, 1);
                    Kotak(g, BataGelap, bx, by + 7, 19, 2);
                }
            }
        }

        static void SakBerdiri(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x - 2, y + 29, 24, 5);
            Kotak(g, SemenGelap, x, y + 2, 20, 30, 5);
            Kotak(g, Semen, x, y, 20, 29, 5);
            Kotak(g, Pita, x, y + 10, 20, 7);
            Kotak(g, Kertas, x + 6, y + 12, 8, 3, 1);
        }

        // ---------- Nota penjualan ----------
        static void Nota(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x + 2, y + 94, 70, 6);
            using (var p = new GraphicsPath())
            {
                var t = new System.Collections.Generic.List<PointF> { P(x, y), P(x + 68, y), P(x + 68, y + 92) };
                for (int i = 0; i < 8; i++) { t.Add(P(x + 68 - i * 8.5f - 4.25f, y + 87)); t.Add(P(x + 68 - (i + 1) * 8.5f, y + 92)); }
                p.AddLines(t.ToArray()); p.CloseFigure();
                Isi(g, Kertas, p);
                using (var pen = new Pen(Garis, 1.2f)) g.DrawPath(pen, p);
            }
            Kotak(g, Kaos, x + 10, y + 9, 32, 5, 2);
            for (int i = 0; i < 4; i++)
            {
                Kotak(g, Garis, x + 10, y + 24 + i * 10, 28, 3, 1.5f);
                Kotak(g, Garis, x + 46, y + 24 + i * 10, 12, 3, 1.5f);
            }
            Kotak(g, Kaos, x + 10, y + 68, 22, 5, 2);
            Kotak(g, Kaos, x + 40, y + 68, 18, 5, 2);
            // cap lunas: lingkaran hijau dengan tanda centang
            using (var pen = new Pen(Color.FromArgb(21, 128, 61), 2.6f)) g.DrawEllipse(pen, x + 50, y + 44, 30, 30);
            using (var pen = new Pen(Color.FromArgb(21, 128, 61), 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { P(x + 57, y + 59), P(x + 63, y + 65), P(x + 74, y + 52) });
            // tumpukan koin
            for (int i = 0; i < 3; i++) { Elips(g, HelmGelap, x - 22, y + 82 - i * 6, 22, 9); Elips(g, Helm, x - 22, y + 80 - i * 6, 22, 9); }
        }

        // ---------- Gerobak dorong (dipakai di keadaan kosong) ----------
        static void Gerobak(Graphics g, float x, float y)
        {
            Elips(g, Color.FromArgb(40, 0, 0, 0), x + 8, y + 56, 104, 6);
            Garis2(g, Kayu, 5, x + 40, y + 34, x + 112, y + 14);    // gagang
            Garis2(g, Logam, 4, x + 50, y + 34, x + 46, y + 56);   // kaki
            Garis2(g, Logam, 4, x + 92, y + 26, x + 96, y + 56);
            Poli(g, Logam, P(x, y + 6), P(x + 80, y + 6), P(x + 66, y + 34), P(x + 16, y + 34));
            Poli(g, Color.FromArgb(140, 152, 168), P(x + 4, y + 6), P(x + 76, y + 6), P(x + 73, y + 12), P(x + 7, y + 12));
            Elips(g, Logam, x + 11, y + 29, 30, 30);
            Elips(g, Ban, x + 12.5f, y + 30.5f, 27, 27);
            Elips(g, Logam, x + 21, y + 39, 10, 10);
        }
    }
}
