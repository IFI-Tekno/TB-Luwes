using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormTransaksi : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private ToolStripStatusLabel lblInfo;
        private SQLiteConnection conn;

        public FormTransaksi()
        {
            Text = "TB. Luwes — Penjualan";
            ClientSize = new Size(920, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Penjualan", "form list — transaksi penjualan toko");

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 72), Width = 240 };
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(316, 70), Width = 90, Height = 30 };
            var btnUbah = new Button { Text = "Ubah", Location = new Point(412, 70), Width = 90, Height = 30 };
            var btnHapus = new Button { Text = "Hapus", Location = new Point(508, 70), Width = 90, Height = 30 };
            Ui.Tombol(btnTambah, true); Ui.Tombol(btnUbah); Ui.Tombol(btnHapus);
            btnTambah.Click += (s, e) => BukaEntri(0);
            btnUbah.Click += (s, e) => BukaEntri(IdTerpilih());
            btnHapus.Click += (s, e) => Hapus();
            Controls.Add(btnTambah); Controls.Add(btnUbah); Controls.Add(btnHapus);

            dgv = new DataGridView { Location = new Point(16, 112), Size = new Size(888, 336) };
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
            string q = @"SELECT t.ID_Transaksi, t.Tanggal, t.Total, t.Bayar, t.Kembalian, t.Diskon,
                                t.PoinDipakai, t.PoinDidapat, p.Nama AS Pelanggan
                         FROM Transaksi t LEFT JOIN Pelanggan p ON p.ID_Pelanggan = t.ID_Pelanggan
                         WHERE t.Tanggal LIKE @c OR p.Nama LIKE @c
                         ORDER BY t.ID_Transaksi DESC";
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
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Transaksi"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormTransaksiEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK) Muat();
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            if (MessageBox.Show("Hapus transaksi ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Detail_Transaksi WHERE ID_Transaksi=@id; DELETE FROM Transaksi WHERE ID_Transaksi=@id;";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Muat();
        }
    }
}
