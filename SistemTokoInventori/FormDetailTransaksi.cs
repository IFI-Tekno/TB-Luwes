using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormDetailTransaksi : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private Label lblKosong;
        private Ui.StatusBar status;
        private SQLiteConnection conn;

        public FormDetailTransaksi()
        {
            Text = "TB. Luwes — Detail Penjualan";
            ClientSize = new Size(920, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Detail Penjualan", "Form list · rincian barang per transaksi", Gambar.Gerobak);

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 73), Width = 240 };
            Ui.Petunjuk(txtCari, "Nama barang atau nomor nota");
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
            Ui.LabelRak(dgv, "Kode");
            dgv.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && dgv.Columns[e.ColumnIndex].Name == "ID_Transaksi" && !(e.Value is DBNull) && e.Value != null)
                { e.Value = Ui.Nota(e.Value); e.FormattingApplied = true; }
            };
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
            Ui.Kolom(dgv, "ID_Detail", "ID", null, false, 40);
            Ui.Kolom(dgv, "ID_Transaksi", "Nota", null, false, 60);
            Ui.Kolom(dgv, "Kode", "Kode", null, false, 80);
            Ui.Kolom(dgv, "Nama_Item", "Barang", null, false, 150);
            Ui.Kolom(dgv, "Qty", "Qty", "#,##0.##", true, 55);
            Ui.Kolom(dgv, "Satuan", "Satuan", null, false, 55);
            Ui.Kolom(dgv, "HargaSatuan", "Harga Satuan", Ui.FormatRp, true, 95);
            Ui.Kolom(dgv, "DiskonItem", "Diskon", Ui.FormatRp, true, 80);
            Ui.Kolom(dgv, "Subtotal", "Subtotal", Ui.FormatRp, true, 100);
            if (dgv.Columns.Contains("Subtotal")) dgv.Columns["Subtotal"].DefaultCellStyle.Font = Ui.Tebal;
            if (dgv.Columns.Contains("ID_Transaksi")) dgv.Columns["ID_Transaksi"].DefaultCellStyle.Font = Ui.Kode;
            Ui.Rapikan(dgv);
        }

        private void Muat()
        {
            // "#0001" juga bisa dicari: tanda # dan nol di depan dibuang sebelum dicocokkan
            string cari = txtCari.Text.Trim();
            string nomor = cari.TrimStart('#').TrimStart('0');
            string q = @"SELECT d.ID_Detail, d.ID_Transaksi, i.Kode, i.Nama AS Nama_Item, d.Qty, i.Satuan,
                                d.HargaSatuan, d.DiskonItem, d.Subtotal
                         FROM Detail_Transaksi d JOIN Item i ON i.ID_Item = d.ID_Item
                         WHERE i.Nama LIKE @c OR i.Kode LIKE @c OR CAST(d.ID_Transaksi AS TEXT) = @n
                         ORDER BY d.ID_Detail DESC";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + cari + "%");
            da.SelectCommand.Parameters.AddWithValue("@n", nomor);
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;

            decimal jumlah = 0;
            foreach (DataRow r in dt.Rows) jumlah += Convert.ToDecimal(r["Subtotal"]);
            status.Info.Text = dt.Rows.Count + " baris  ·  subtotal " + Ui.Rp(jumlah);

            lblKosong.Visible = dt.Rows.Count == 0;
            lblKosong.Text = cari == ""
                ? "Belum ada barang terjual. Buat nota di menu Penjualan, lalu tekan Tambah (Ctrl+N) di sini."
                : "Tidak ada baris untuk \"" + cari + "\". Tekan Esc untuk menghapus pencarian.";
        }

        private int IdTerpilih()
        {
            if (dgv.SelectedRows.Count == 0) return 0;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Detail"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormDetailEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Muat();
                Ui.Pilih(dgv, "ID_Detail", f.IdTersimpan);
                status.Lapor((id == 0 ? "Ditambahkan ke " : "Disimpan di ") + f.NamaTersimpan + ". Stok dan total nota sudah diperbarui.");
            }
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            string barang = Convert.ToString(dgv.SelectedRows[0].Cells["Nama_Item"].Value);
            if (MessageBox.Show("Hapus " + barang + " dari nota ini?\nStok barang dikembalikan dan total nota dihitung ulang.",
                                "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            // Satu transaksi database: hapus baris, kembalikan stok, hitung ulang total & poin nota
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    object idTrx = null, idItem = null; double qty = 0;
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "SELECT ID_Transaksi, ID_Item, Qty FROM Detail_Transaksi WHERE ID_Detail=@id";
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                            if (r.Read()) { idTrx = r["ID_Transaksi"]; idItem = r["ID_Item"]; qty = Convert.ToDouble(r["Qty"]); }
                    }
                    ConnectionManager.Jalankan(conn, tx, "DELETE FROM Detail_Transaksi WHERE ID_Detail=@p0", id);
                    if (idTrx != null)
                    {
                        ConnectionManager.UbahStok(conn, tx, idItem, qty);
                        ConnectionManager.HitungUlangTransaksi(conn, tx, idTrx);
                    }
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
            status.Lapor("Dihapus: " + barang + ". Stok dikembalikan, total nota diperbarui.");
        }
    }
}
