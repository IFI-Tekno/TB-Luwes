using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    // CRUD Barang -> DB_Barang.db (tabel Barang)
    public class FormBarang : Form
    {
        private DataGridView grid;
        private TextBox txtNama, txtSatuan, txtHarga, txtStok;
        private SQLiteConnection conn;

        public FormBarang()
        {
            Text = "TB. Luwes — Barang";
            ClientSize = new Size(680, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Barang", "kelola stok & harga di DB_Barang");

            conn = ConnectionManager.GetBarang();

            grid = new DataGridView { Location = new Point(16, 80), Size = new Size(648, 250) };
            Ui.Tabel(grid);
            grid.CellClick += GridClick;
            Controls.Add(grid);

            int y = 348;
            Controls.Add(new Label { Text = "Nama", Location = new Point(12, y + 4), AutoSize = true });
            txtNama = new TextBox { Location = new Point(60, y), Width = 120 };
            Controls.Add(txtNama);

            Controls.Add(new Label { Text = "Satuan", Location = new Point(195, y + 4), AutoSize = true });
            txtSatuan = new TextBox { Location = new Point(250, y), Width = 60 };
            Controls.Add(txtSatuan);

            Controls.Add(new Label { Text = "Harga", Location = new Point(325, y + 4), AutoSize = true });
            txtHarga = new TextBox { Location = new Point(375, y), Width = 90 };
            Controls.Add(txtHarga);

            Controls.Add(new Label { Text = "Stok", Location = new Point(480, y + 4), AutoSize = true });
            txtStok = new TextBox { Location = new Point(520, y), Width = 60 };
            Controls.Add(txtStok);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(16, 398), Width = 96, Height = 34 };
            Ui.Tombol(btnTambah, primary: true);
            btnTambah.Click += Tambah;
            Controls.Add(btnTambah);

            var btnUpdate = new Button { Text = "Update", Location = new Point(120, 398), Width = 96, Height = 34 };
            Ui.Tombol(btnUpdate);
            btnUpdate.Click += UpdateBarang;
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
            ConnectionManager.IsiGrid(grid, conn, "SELECT id, nama, satuan, harga, stok FROM Barang");
        }

        private void GridClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var r = grid.Rows[e.RowIndex];
            txtNama.Text = "" + r.Cells["nama"].Value;
            txtSatuan.Text = "" + r.Cells["satuan"].Value;
            txtHarga.Text = "" + r.Cells["harga"].Value;
            txtStok.Text = "" + r.Cells["stok"].Value;
        }

        private bool FormValid()
        {
            if (txtNama.Text.Trim() == "" || txtSatuan.Text.Trim() == "") return false;
            long h, s;
            if (!long.TryParse(txtHarga.Text, out h) || !long.TryParse(txtStok.Text, out s)) return false;
            return true;
        }

        private void Tambah(object sender, EventArgs e)
        {
            if (!FormValid()) { MessageBox.Show("Isi semua kolom dengan benar."); return; }
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Barang (nama, satuan, harga, stok) VALUES (@n, @s, @h, @t)";
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@s", txtSatuan.Text.Trim());
            cmd.Parameters.AddWithValue("@h", long.Parse(txtHarga.Text));
            cmd.Parameters.AddWithValue("@t", long.Parse(txtStok.Text));
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void UpdateBarang(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Pilih baris dulu di tabel."); return; }
            if (!FormValid()) { MessageBox.Show("Isi semua kolom dengan benar."); return; }
            long id = Convert.ToInt64(grid.SelectedRows[0].Cells["id"].Value);
            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Barang SET nama=@n, satuan=@s, harga=@h, stok=@t WHERE id=@id";
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@s", txtSatuan.Text.Trim());
            cmd.Parameters.AddWithValue("@h", long.Parse(txtHarga.Text));
            cmd.Parameters.AddWithValue("@t", long.Parse(txtStok.Text));
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void Hapus(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Pilih baris dulu di tabel."); return; }
            long id = Convert.ToInt64(grid.SelectedRows[0].Cells["id"].Value);
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Barang WHERE id=@id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Kosongkan(); MuatUlang();
        }

        private void Kosongkan()
        {
            txtNama.Text = txtSatuan.Text = txtHarga.Text = txtStok.Text = "";
        }
    }
}
