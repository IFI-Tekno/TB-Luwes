using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    // CRUD Supplier -> DB_Supplier.db (tabel Supplier)
    public class FormSupplier : Form
    {
        private DataGridView grid;
        private TextBox txtNama, txtTelepon;
        private SQLiteConnection conn;

        public FormSupplier()
        {
            Text = "TB. Luwes — Supplier";
            ClientSize = new Size(560, 440);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Supplier", "data pemasok di DB_Supplier");

            conn = ConnectionManager.GetSupplier();

            grid = new DataGridView { Location = new Point(16, 80), Size = new Size(528, 250) };
            Ui.Tabel(grid);
            grid.CellClick += GridClick;
            Controls.Add(grid);

            int y = 348;
            Controls.Add(new Label { Text = "Nama", Location = new Point(12, y + 4), AutoSize = true });
            txtNama = new TextBox { Location = new Point(60, y), Width = 200 };
            Controls.Add(txtNama);

            Controls.Add(new Label { Text = "Telepon", Location = new Point(275, y + 4), AutoSize = true });
            txtTelepon = new TextBox { Location = new Point(335, y), Width = 140 };
            Controls.Add(txtTelepon);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(16, 398), Width = 96, Height = 34 };
            Ui.Tombol(btnTambah, primary: true);
            btnTambah.Click += Tambah;
            Controls.Add(btnTambah);

            var btnUpdate = new Button { Text = "Update", Location = new Point(120, 398), Width = 96, Height = 34 };
            Ui.Tombol(btnUpdate);
            btnUpdate.Click += UpdateSupplier;
            Controls.Add(btnUpdate);

            var btnHapus = new Button { Text = "Hapus", Location = new Point(224, 398), Width = 96, Height = 34 };
            Ui.Tombol(btnHapus);
            btnHapus.Click += Hapus;
            Controls.Add(btnHapus);

            FormClosed += (s2, e2) => { try { conn.Close(); conn.Dispose(); } catch { } };
            MuatUlang();
        }

        private void MuatUlang()
        {
            ConnectionManager.IsiGrid(grid, conn, "SELECT id, nama, telepon FROM Supplier");
        }

        private void GridClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var r = grid.Rows[e.RowIndex];
            txtNama.Text = "" + r.Cells["nama"].Value;
            txtTelepon.Text = "" + r.Cells["telepon"].Value;
        }

        private void Tambah(object sender, EventArgs e)
        {
            if (txtNama.Text.Trim() == "") { MessageBox.Show("Nama wajib diisi."); return; }
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Supplier (nama, telepon) VALUES (@n, @t)";
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@t", txtTelepon.Text.Trim());
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void UpdateSupplier(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Pilih baris dulu di tabel."); return; }
            if (txtNama.Text.Trim() == "") { MessageBox.Show("Nama wajib diisi."); return; }
            long id = Convert.ToInt64(grid.SelectedRows[0].Cells["id"].Value);
            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Supplier SET nama=@n, telepon=@t WHERE id=@id";
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@t", txtTelepon.Text.Trim());
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void Hapus(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Pilih baris dulu di tabel."); return; }
            long id = Convert.ToInt64(grid.SelectedRows[0].Cells["id"].Value);
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Supplier WHERE id=@id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void Kosongkan()
        {
            txtNama.Text = txtTelepon.Text = "";
        }
    }
}
