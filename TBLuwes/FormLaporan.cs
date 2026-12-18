using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TBLuwes
{
    // Laporan: baca semua transaksi + jumlahkan omzet
    public class FormLaporan : Form
    {
        private DataGridView grid;
        private Label lblTotal;
        private SQLiteConnection dbTransaksi;

        public FormLaporan()
        {
            Text = "TB. Luwes — Laporan";
            ClientSize = new Size(660, 430);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Laporan", "rekap transaksi dari DB_Transaksi");

            dbTransaksi = ConnectionManager.GetTransaksi();

            grid = new DataGridView { Location = new Point(16, 80), Size = new Size(628, 270) };
            Ui.Tabel(grid);
            Controls.Add(grid);

            lblTotal = new Label
            {
                Location = new Point(16, 366),
                AutoSize = true,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Ui.Teks,
                Text = "Total omzet: Rp 0"
            };
            Controls.Add(lblTotal);

            var btnMuat = new Button { Text = "Muat Laporan", Location = new Point(500, 358), Size = new Size(144, 38) };
            Ui.Tombol(btnMuat, primary: true);
            btnMuat.Click += (s, e) => Muat();
            Controls.Add(btnMuat);

            FormClosed += (s2, e2) => { try { dbTransaksi.Close(); dbTransaksi.Dispose(); } catch { } };
            Muat(); // langsung tampil saat form dibuka
        }

        private void Muat()
        {
            ConnectionManager.IsiGrid(grid, dbTransaksi,
                "SELECT id, tanggal, nama_barang, qty, total FROM Transaksi ORDER BY id DESC");

            long total = 0;
            var dt = grid.DataSource as DataTable;
            if (dt != null)
            {
                foreach (DataRow r in dt.Rows) total += Convert.ToInt64(r["total"]);
            }
            lblTotal.Text = "Total omzet: Rp " + total.ToString("N0");
        }
    }
}
