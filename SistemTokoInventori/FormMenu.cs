using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Menu utama: tiga tombol besar. Ditimpa menu.html bila WebView2 tersedia.
    public class FormMenu : Form
    {
        private static readonly string[] NamaMenu = { "Gudang", "Mutasi", "Supplier" };   // nama di Layar.Buat = nama gambar
        private readonly Button[] tombol = new Button[3];

        public FormMenu()
        {
            Text = "TB. Luwes";
            ClientSize = new Size(900, 500);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Ui.Header(this, "TB. Luwes", "Sistem inventori gudang", "kuli");
            StartPosition = FormStartPosition.CenterScreen;

            for (int i = 0; i < 3; i++)
            {
                string nama = NamaMenu[i];
                tombol[i] = Ui.Tombol(this, nama, 24 + i * 289, 88, (s, e) => Buka(nama));
                tombol[i].Size = new Size(274, 350);
                tombol[i].Image = new Bitmap(GambarBarang.Ilustrasi(nama.ToLower()) ?? new Bitmap(1, 1), 170, 117);
                tombol[i].TextImageRelation = TextImageRelation.ImageAboveText;
            }
            Ui.Tombol(this, "Cadangkan data", 24, 453, (s, e) => Jalankan(Cadangan.PilihLaluSimpan)).Width = 130;
            Ui.Tombol(this, "Pulihkan data", 164, 453, (s, e) => Jalankan(Cadangan.PilihLaluPulihkan)).Width = 130;
            Ui.Tombol(this, "Periksa data", 304, 453, (s, e) => Jalankan(f => Aturan.Laporan())).Width = 130;
            Ui.Tombol(this, "Ganti akun", 746, 453, (s, e) => GantiAkun()).Width = 130;
            TampilkanRingkasan();
            TampilanWeb.Pasang(this, "menu.html");
        }

        private void Buka(string nama)
        {
            Jalankan(f =>
            {
                using (var layar = Layar.Buat(nama)) layar.ShowDialog(this);
                return "";
            });
        }

        private void Jalankan(Func<Form, string> aksi)
        {
            try
            {
                string hasil = aksi(this);
                if (hasil != "") MessageBox.Show(hasil, Text);
            }
            catch (Exception ex) { MessageBox.Show(Galat.Pesan(ex), "Tidak berhasil"); }
            if (Akun.Id == 0) GantiAkun();   // setelah memulihkan data
            else TampilkanRingkasan();
        }

        // Kembali ke layar masuk. Kalau dibatalkan, aplikasi ditutup.
        public void GantiAkun()
        {
            Akun.Keluar();
            Hide();
            using (var login = new FormLogin())
                if (login.ShowDialog() != DialogResult.OK) { Close(); return; }
            Show();
            TampilkanRingkasan();
        }

        private void TampilkanRingkasan()
        {
            Dictionary<string, object> r;
            using (var db = new Db()) r = Gudang.Ringkasan(db);
            tombol[0].Text = "Gudang\n" + r["barang"] + " barang, " + r["terisi"] + " dari " + r["kapasitas"] + " slot terisi";
            tombol[1].Text = "Keluar Masuk\n" + r["hariIni"] + " catatan hari ini";
            tombol[2].Text = "Supplier\n" + r["supplier"] + " pemasok, " + r["belanja"] + " barang perlu dibeli";
        }
    }
}
