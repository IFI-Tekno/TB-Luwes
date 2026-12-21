using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormSupplier : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private ToolStripStatusLabel lblInfo;
        private SQLiteConnection conn;

        public FormSupplier()
        {
            Text = "TB. Luwes — Supplier";
            ClientSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Supplier", "form list — pemasok material bangunan");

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

            var status = new StatusStrip();
            lblInfo = new ToolStripStatusLabel { Text = "0 data" };
            status.Items.Add(lblInfo);
            Controls.Add(status);

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            Muat();
        }

        private void Muat()
        {
            string q = "SELECT ID_Supplier, Nama_Supplier, Kontak, Alamat FROM Supplier " +
                       "WHERE Nama_Supplier LIKE @c OR Kontak LIKE @c ORDER BY ID_Supplier";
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
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Supplier"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormSupplierEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK) Muat();
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            if (MessageBox.Show("Hapus supplier ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Supplier WHERE ID_Supplier=@id";
            cmd.Parameters.AddWithValue("@id", id);
            try { cmd.ExecuteNonQuery(); }
            catch (SQLiteException) { MessageBox.Show("Supplier masih dipakai di tabel Item."); return; }
            Muat();
        }
    }
}
