using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormItem : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private ToolStripStatusLabel lblInfo;
        private SQLiteConnection conn;

        public FormItem()
        {
            Text = "TB. Luwes — Barang";
            ClientSize = new Size(920, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Barang", "form list — material, alat & jasa bangunan");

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
            string q = @"SELECT i.ID_Item, i.Kode, i.Nama, i.Tipe, i.HargaBeli, i.HargaJual, i.Stok, i.MinStok,
                                i.Satuan, i.Barcode, i.ID_Supplier, s.Nama_Supplier
                         FROM Item i LEFT JOIN Supplier s ON s.ID_Supplier = i.ID_Supplier
                         WHERE i.Nama LIKE @c OR i.Kode LIKE @c OR i.Barcode LIKE @c
                         ORDER BY i.ID_Item";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;
            lblInfo.Text = dt.Rows.Count + " data";
            if (dgv.Columns.Contains("ID_Supplier")) dgv.Columns["ID_Supplier"].Visible = false;
        }

        private int IdTerpilih()
        {
            if (dgv.SelectedRows.Count == 0) return 0;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Item"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormItemEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK) Muat();
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            if (MessageBox.Show("Hapus item ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Item WHERE ID_Item=@id";
            cmd.Parameters.AddWithValue("@id", id);
            try { cmd.ExecuteNonQuery(); }
            catch (SQLiteException) { MessageBox.Show("Item masih dipakai di Detail_Transaksi."); return; }
            Muat();
        }
    }
}
