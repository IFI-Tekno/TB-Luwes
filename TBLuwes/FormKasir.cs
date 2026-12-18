using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    // Kasir: pilih barang di tabel -> isi qty -> simpan transaksi + kurangi stok
    public class FormKasir : Form
    {
        private DataGridView grid;
        private NumericUpDown numQty;
        private Label lblBarang, lblTotal;
        private SQLiteConnection dbBarang, dbTransaksi;

        public FormKasir()
        {
            Text = "TB. Luwes — Kasir";
            ClientSize = new Size(620, 430);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Kasir", "pilih barang, tentukan jumlah, lalu proses");

            dbBarang = ConnectionManager.GetBarang();
            dbTransaksi = ConnectionManager.GetTransaksi();

            grid = new DataGridView { Location = new Point(16, 80), Size = new Size(588, 220) };
            Ui.Tabel(grid);
            Controls.Add(grid);

            lblBarang = new Label
            {
                Location = new Point(16, 312),
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Ui.Teks
            };
            Controls.Add(lblBarang);

            Controls.Add(new Label { Text = "Jumlah:", Location = new Point(16, 348), AutoSize = true, ForeColor = Ui.Teks });
            numQty = new NumericUpDown { Location = new Point(76, 344), Minimum = 1, Maximum = 100000, Width = 80 };
            numQty.ValueChanged += (s, e) => PerbaruiLabel();
            Controls.Add(numQty);

            lblTotal = new Label
            {
                Location = new Point(180, 348),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Ui.Aksen
            };
            Controls.Add(lblTotal);


            var btnProses = new Button { Text = "Proses Transaksi", Location = new Point(440, 340), Size = new Size(164, 38) };
            Ui.Tombol(btnProses, primary: true);
            btnProses.Click += Proses;
            Controls.Add(btnProses);

            grid.CellClick += (s, e) => PerbaruiLabel();
            FormClosed += (s2, e2) =>
            {
                try { dbBarang.Close(); dbBarang.Dispose(); } catch { }
                try { dbTransaksi.Close(); dbTransaksi.Dispose(); } catch { }
            };
            MuatUlang();
        }

        private void MuatUlang()
        {
            ConnectionManager.IsiGrid(grid, dbBarang, "SELECT id, nama, satuan, harga, stok FROM Barang WHERE stok > 0");
            PerbaruiLabel();
        }

        private DataRow BarisTerpilih()
        {
            if (grid.SelectedRows.Count == 0) return null;
            var r = grid.SelectedRows[0].DataBoundItem as DataRowView;
            return r == null ? null : r.Row;
        }

        private void PerbaruiLabel()
        {
            var r = BarisTerpilih();
            if (r == null)
            {
                lblBarang.Text = "Belum memilih barang";
                lblTotal.Text = "";
                return;
            }
            long harga = Convert.ToInt64(r["harga"]);
            long total = harga * (long)numQty.Value;
            lblBarang.Text = r["nama"] + "  (" + r["satuan"] + ")  —  Rp " + harga.ToString("N0");
            lblTotal.Text = "Total: Rp " + total.ToString("N0");
        }

        private void Proses(object sender, EventArgs e)
        {
            var r = BarisTerpilih();
            if (r == null) { MessageBox.Show("Pilih barang dulu di tabel."); return; }

            long id = Convert.ToInt64(r["id"]);
            string nama = "" + r["nama"];
            long harga = Convert.ToInt64(r["harga"]);
            long stok = Convert.ToInt64(r["stok"]);
            long qty = (long)numQty.Value;

            if (qty > stok) { MessageBox.Show("Stok tidak cukup! Sisa: " + stok); return; }

            // 1) catat transaksi ke DB_Transaksi
            var ins = dbTransaksi.CreateCommand();
            ins.CommandText = "INSERT INTO Transaksi (tanggal, nama_barang, qty, total) VALUES (datetime('now','localtime'), @n, @q, @t)";
            ins.Parameters.AddWithValue("@n", nama);
            ins.Parameters.AddWithValue("@q", qty);
            ins.Parameters.AddWithValue("@t", harga * qty);
            ins.ExecuteNonQuery();

            // 2) kurangi stok di DB_Barang
            var upd = dbBarang.CreateCommand();
            upd.CommandText = "UPDATE Barang SET stok = stok - @q WHERE id = @id";
            upd.Parameters.AddWithValue("@q", qty);
            upd.Parameters.AddWithValue("@id", id);
            upd.ExecuteNonQuery();

            MessageBox.Show("Transaksi berhasil dicatat.");
            numQty.Value = 1;
            MuatUlang();
        }
    }
}
