using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormPelanggan : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private StatusStrip status;
        private ToolStripStatusLabel lblInfo;
        private SQLiteConnection conn;

        public FormPelanggan()
        {
            Text = "TB. Luwes — Pelanggan";
            ClientSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Pelanggan", "form list — data pelanggan toko bangunan");

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 72), Width = 220 };
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(300, 70), Width = 90, Height = 30 };
            var btnUbah = new Button { Text = "Ubah", Location = new Point(396, 70), Width = 90, Height = 30 };
            var btnHapus = new Button { Text = "Hapus", Location = new Point(492, 70), Width = 90, Height = 30 };
            Ui.Tombol(btnTambah, true); Ui.Tombol(btnUbah); Ui.Tombol(btnHapus);
            btnTambah.Click += (s, e) => BukaEntri(0);
            btnUbah.Click += (s, e) => BukaEntri(IdTerpilih());
            btnHapus.Click += (s, e) => Hapus();
            Controls.Add(btnTambah); Controls.Add(btnUbah); Controls.Add(btnHapus);

            dgv = new DataGridView { Location = new Point(16, 112), Size = new Size(788, 320) };
            Ui.Tabel(dgv);
            dgv.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) BukaEntri(IdTerpilih()); };
            Controls.Add(dgv);

            status = new StatusStrip();
            lblInfo = new ToolStripStatusLabel { Text = "0 data" };
            status.Items.Add(lblInfo);
            Controls.Add(status);

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            Muat();
        }

        private void Muat()
        {
            string q = "SELECT ID_Pelanggan, Nama, Telepon, Alamat, Poin FROM Pelanggan " +
                       "WHERE Nama LIKE @c OR Telepon LIKE @c ORDER BY ID_Pelanggan";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;
            lblInfo.Text = dt.Rows.Count + " data";
        }

        private int IdTerpilih()
        {
            if (dgv.SelectedRows.Count == 0) return 0;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Pelanggan"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormPelangganEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK) Muat();
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            if (MessageBox.Show("Hapus pelanggan ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Pelanggan WHERE ID_Pelanggan=@id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Muat();
        }
    }
}
