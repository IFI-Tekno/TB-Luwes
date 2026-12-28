using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormTransaksi : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private Label lblKosong;
        private Ui.StatusBar status;
        private SQLiteConnection conn;

        public FormTransaksi()
        {
            Text = "TB. Luwes — Penjualan";
            ClientSize = new Size(920, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Penjualan", "Form list · transaksi penjualan toko", Gambar.Nota);

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 73), Width = 240 };
            Ui.Petunjuk(txtCari, "Nama pelanggan atau tanggal (2026-12)");
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(316, 70), Width = 90, Height = 30 };
            var btnUbah = new Button { Text = "Ubah", Location = new Point(412, 70), Width = 90, Height = 30 };
            var btnHapus = new Button { Text = "Hapus", Location = new Point(508, 70), Width = 90, Height = 30 };
            Ui.Tombol(btnTambah, true); Ui.Tombol(btnUbah); Ui.TombolHapus(btnHapus);
            btnTambah.Click += (s, e) => BukaEntri(0);
            btnUbah.Click += (s, e) => BukaEntri(IdTerpilih());
            btnHapus.Click += (s, e) => Hapus();
            Controls.Add(btnTambah); Controls.Add(btnUbah); Controls.Add(btnHapus);

            dgv = new DataGridView { Location = new Point(16, 112), Size = new Size(888, 336) };
            Ui.Tabel(dgv);
            dgv.CellFormatting += Format;
            dgv.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) BukaEntri(IdTerpilih()); };
            dgv.DataBindingComplete += (s, e) => AturKolom();
            Controls.Add(dgv);
            lblKosong = Ui.Kosong(dgv);

            status = new Ui.StatusBar(this, Ui.PintasanList);
            Ui.PolaList(this, dgv, txtCari, btnTambah, btnUbah, btnHapus);

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            Muat();
        }

        private void AturKolom()
        {
            Ui.Kolom(dgv, "ID_Transaksi", "Nota", null, false, 55);
            Ui.Kolom(dgv, "Tanggal", "Tanggal", null, false, 135);
            Ui.Kolom(dgv, "Pelanggan", "Pelanggan", null, false, 110);
            Ui.Kolom(dgv, "Total", "Total", Ui.FormatRp, true, 90);
            Ui.Kolom(dgv, "Bayar", "Bayar", Ui.FormatRp, true, 90);
            Ui.Kolom(dgv, "Kembalian", "Kembalian", Ui.FormatRp, true, 100);
            Ui.Kolom(dgv, "Diskon", "Diskon", Ui.FormatRp, true, 75);
            Ui.Kolom(dgv, "PoinDipakai", "Poin pakai", "#,##0", true, 55);
            Ui.Kolom(dgv, "PoinDidapat", "Poin dapat", "#,##0", true, 55);
            if (dgv.Columns.Contains("Total")) dgv.Columns["Total"].DefaultCellStyle.Font = Ui.Tebal;
            if (dgv.Columns.Contains("ID_Transaksi")) dgv.Columns["ID_Transaksi"].DefaultCellStyle.Font = Ui.Kode;
            Ui.Rapikan(dgv);
        }

        // Nomor nota #0001, tanggal gaya Indonesia, kembalian minus ditulis "kurang" berwarna merah
        private void Format(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value == null || e.Value is DBNull) return;
            string kol = dgv.Columns[e.ColumnIndex].Name;
            if (kol == "ID_Transaksi") { e.Value = Ui.Nota(e.Value); e.FormattingApplied = true; }
            else if (kol == "Tanggal")
            {
                DateTime t;
                if (DateTime.TryParseExact(Convert.ToString(e.Value), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                { e.Value = t.ToString("d MMM yyyy, HH.mm", Ui.Id); e.FormattingApplied = true; }
            }
            else if (kol == "Kembalian")
            {
                decimal v = Convert.ToDecimal(e.Value);
                if (v < 0)
                {
                    e.Value = "kurang " + Ui.Rp(-v);
                    e.CellStyle.ForeColor = Ui.Bahaya;
                    e.CellStyle.SelectionForeColor = Ui.Bahaya;
                    e.CellStyle.Font = Ui.Tebal;
                    e.FormattingApplied = true;
                }
            }
        }

        private void Muat()
        {
            string q = @"SELECT t.ID_Transaksi, t.Tanggal, COALESCE(p.Nama, '(umum)') AS Pelanggan, t.Total, t.Bayar,
                                t.Kembalian, t.Diskon, t.PoinDipakai, t.PoinDidapat
                         FROM Transaksi t LEFT JOIN Pelanggan p ON p.ID_Pelanggan = t.ID_Pelanggan
                         WHERE t.Tanggal LIKE @c OR COALESCE(p.Nama, '(umum)') LIKE @c
                         ORDER BY t.ID_Transaksi DESC";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;

            decimal omzet = 0;
            foreach (DataRow r in dt.Rows) omzet += Convert.ToDecimal(r["Total"]);
            status.Info.Text = dt.Rows.Count + " nota  ·  total " + Ui.Rp(omzet);

            lblKosong.Visible = dt.Rows.Count == 0;
            lblKosong.Text = txtCari.Text.Trim() == ""
                ? "Belum ada penjualan. Tekan Tambah (Ctrl+N) untuk membuat nota, lalu isi barangnya di Detail Penjualan."
                : "Tidak ada nota untuk \"" + txtCari.Text.Trim() + "\". Tekan Esc untuk menghapus pencarian.";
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
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Muat();
                Ui.Pilih(dgv, "ID_Transaksi", f.IdTersimpan);
                status.Lapor((id == 0 ? "Nota dibuat: " : "Disimpan: ") + Ui.Nota(f.IdTersimpan) +
                             (id == 0 ? ". Tambahkan barangnya di Detail Penjualan." : ""));
            }
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            long baris = Convert.ToInt64(ConnectionManager.Skalar(conn, null, "SELECT COUNT(*) FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id));
            string pesan = "Hapus nota " + Ui.Nota(id) + (baris > 0 ? " beserta " + baris + " baris barangnya?\nStok barang dan poin pelanggan akan dikembalikan." : "?") +
                           "\nData yang dihapus tidak bisa dikembalikan.";
            if (MessageBox.Show(pesan, "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            // Satu transaksi database: kembalikan stok tiap barang & poin pelanggan, lalu hapus detail dan nota
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    var detail = new DataTable();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "SELECT ID_Item, Qty FROM Detail_Transaksi WHERE ID_Transaksi=@id";
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader()) detail.Load(r);
                    }
                    foreach (DataRow d in detail.Rows) ConnectionManager.UbahStok(conn, tx, d["ID_Item"], Convert.ToDouble(d["Qty"]));

                    object idPelanggan = null; long dipakai = 0, didapat = 0;
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "SELECT ID_Pelanggan, PoinDipakai, PoinDidapat FROM Transaksi WHERE ID_Transaksi=@id";
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                            if (r.Read())
                            {
                                idPelanggan = r["ID_Pelanggan"];
                                dipakai = r["PoinDipakai"] is DBNull ? 0 : Convert.ToInt64(r["PoinDipakai"]);
                                didapat = r["PoinDidapat"] is DBNull ? 0 : Convert.ToInt64(r["PoinDidapat"]);
                            }
                    }
                    ConnectionManager.UbahPoin(conn, tx, idPelanggan, dipakai - didapat);

                    ConnectionManager.Jalankan(conn, tx, "DELETE FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id);
                    ConnectionManager.Jalankan(conn, tx, "DELETE FROM Transaksi WHERE ID_Transaksi=@p0", id);
                    tx.Commit();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    status.Lapor("Gagal menghapus: " + ex.Message, false);
                    return;
                }
            }
            Muat();
            status.Lapor("Dihapus: nota " + Ui.Nota(id));
        }
    }
}
