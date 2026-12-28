using System;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Pola "Form List" untuk semua menu: pencarian, tabel, dan tombol Tambah / Ubah / Hapus.
    // Kelas turunannya cukup menyebut query, form entri, dan cara menghapusnya.
    // Kolom pertama query harus bernama ID, dan @p0 adalah kata yang dicari.
    public abstract class FormList : Form
    {
        private readonly TextBox txtCari = new TextBox { MaxLength = 100 };
        private readonly DataGridView dgv = new DataGridView();

        protected abstract string Query { get; }
        protected virtual void HapusData(Db db, long id) { }
        protected virtual string Entri { get { return null; } }   // nama form entri di Layar.Buat; null = tanpa Tambah/Ubah/Hapus
        protected virtual void TombolLain(int x) { }

        protected FormList(string judul, string ket, string gambar, string halaman)
        {
            Text = "TB. Luwes: " + judul;
            ClientSize = new Size(1200, 760);
            MinimumSize = new Size(960, 640);
            Ui.Header(this, judul, ket, gambar);

            Controls.Add(new Label { Text = "Cari", Location = new Point(16, 84), AutoSize = true });
            txtCari.SetBounds(56, 80, 260, 24);
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            const int x = 332;
            if (Entri != null)
            {
                Ui.Tombol(this, "Tambah", x, 76, (s, e) => BukaEntri(0), true);
                Ui.Tombol(this, "Ubah", x + 108, 76, (s, e) => BukaEntri(IdTerpilih));
                dgv.CellDoubleClick += (s, e) => BukaEntri(IdTerpilih);
                Ui.Tombol(this, "Hapus", x + 216, 76, (s, e) => Hapus());
            }
            else TombolLain(x);

            dgv.SetBounds(16, 120, ClientSize.Width - 32, ClientSize.Height - 136);
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Ui.Tabel(dgv);
            Controls.Add(dgv);

            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => Muat();
            TampilanWeb.Pasang(this, halaman);
        }

        private int IdTerpilih { get { return dgv.CurrentRow == null ? 0 : Convert.ToInt32(dgv.CurrentRow.Cells["ID"].Value); } }

        private void Muat()
        {
            using (var db = new Db()) dgv.DataSource = db.Tabel(Query, "%" + txtCari.Text.Trim() + "%");
            foreach (DataGridViewColumn k in dgv.Columns)
                if (k.ValueType == typeof(double)) k.DefaultCellStyle.Format = "#,##0.##";
        }

        private void BukaEntri(int id) { BukaLayar(Entri, id); }

        protected void BukaLayar(string nama, int id = 0)
        {
            try
            {
                using (var f = Layar.Buat(nama, id)) f.ShowDialog(this);
                Muat();
            }
            catch (Exception ex) { MessageBox.Show(Galat.Pesan(ex), "Tidak bisa dibuka"); }   // misalnya petugas membuka layar pemilik
        }

        private void Hapus()
        {
            if (IdTerpilih == 0 || !Ui.Yakin("Hapus data yang dipilih? Data tidak bisa dikembalikan.")) return;
            try
            {
                using (var db = new Db()) HapusData(db, IdTerpilih);
                Muat();
            }
            catch (Exception ex) { MessageBox.Show(Galat.Pesan(ex), "Tidak bisa dihapus"); }
        }
    }
}
