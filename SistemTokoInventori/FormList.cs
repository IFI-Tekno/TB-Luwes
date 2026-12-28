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
        protected abstract void HapusData(Db db, long id);
        protected virtual string Entri { get { return null; } }   // nama form entri di Layar.Buat; null = tanpa Tambah/Ubah

        protected FormList(string judul, string ket)
        {
            Text = "TB. Luwes: " + judul;
            ClientSize = new Size(1200, 760);
            MinimumSize = new Size(960, 640);
            Ui.Header(this, judul, ket, judul.ToLower());

            Controls.Add(new Label { Text = "Cari", Location = new Point(16, 84), AutoSize = true });
            txtCari.SetBounds(56, 80, 260, 24);
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            int x = 332;
            if (Entri != null)
            {
                Ui.Tombol(this, "Tambah", x, 76, (s, e) => BukaEntri(0), true);
                Ui.Tombol(this, "Ubah", x + 108, 76, (s, e) => BukaEntri(IdTerpilih));
                dgv.CellDoubleClick += (s, e) => BukaEntri(IdTerpilih);
                x += 216;
            }
            Ui.Tombol(this, "Hapus", x, 76, (s, e) => Hapus());

            dgv.SetBounds(16, 120, ClientSize.Width - 32, ClientSize.Height - 136);
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Ui.Tabel(dgv);
            Controls.Add(dgv);

            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => Muat();
            TampilanWeb.Pasang(this, judul.ToLower() + ".html");
        }

        private int IdTerpilih { get { return dgv.CurrentRow == null ? 0 : Convert.ToInt32(dgv.CurrentRow.Cells["ID"].Value); } }

        private void Muat()
        {
            using (var db = new Db()) dgv.DataSource = db.Tabel(Query, "%" + txtCari.Text.Trim() + "%");
            foreach (DataGridViewColumn k in dgv.Columns)
                if (k.ValueType == typeof(double)) k.DefaultCellStyle.Format = "#,##0.##";
        }

        private void BukaEntri(int id)
        {
            using (var f = Layar.Buat(Entri, id))
                if (f.ShowDialog(this) == DialogResult.OK) Muat();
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
