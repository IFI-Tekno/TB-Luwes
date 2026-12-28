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
        private CheckBox chkRestok;
        private Label lblKosong;
        private Ui.StatusBar status;
        private SQLiteConnection conn;

        public FormItem()
        {
            Text = "TB. Luwes — Barang";
            ClientSize = new Size(920, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Barang", "Form list · material, alat & jasa bangunan", Gambar.Bata);

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 73), Width = 240 };
            Ui.Petunjuk(txtCari, "Nama, kode, atau barcode");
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

            // Saring cepat: hanya barang yang stoknya di bawah/sama dengan Min Stok
            chkRestok = new CheckBox
            {
                Text = "Hanya yang perlu restok", AutoSize = true, Location = new Point(616, 76),
                ForeColor = Ui.Teks, Cursor = Cursors.Hand, UseMnemonic = false
            };
            chkRestok.CheckedChanged += (s, e) => Muat();
            Controls.Add(chkRestok);

            dgv = new DataGridView { Location = new Point(16, 112), Size = new Size(888, 336) };
            Ui.Tabel(dgv);
            Ui.LabelRak(dgv, "Kode");
            dgv.CellPainting += GambarStok;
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
            Ui.Kolom(dgv, "ID_Item", "ID", null, false, 35);
            Ui.Kolom(dgv, "Kode", "Kode", null, false, 80);
            Ui.Kolom(dgv, "Nama", "Nama", null, false, 170);
            Ui.Kolom(dgv, "Tipe", "Tipe", null, false, 70);
            Ui.Kolom(dgv, "HargaBeli", "Harga Beli", Ui.FormatRp, true, 95);
            Ui.Kolom(dgv, "HargaJual", "Harga Jual", Ui.FormatRp, true, 100);
            Ui.Kolom(dgv, "Stok", "Stok", "#,##0.##", false, 110);
            Ui.Kolom(dgv, "MinStok", "Min", "#,##0.##", false, 45);
            Ui.Kolom(dgv, "Satuan", "Satuan", null, false, 55);
            Ui.Kolom(dgv, "Barcode", "Barcode", null, false, 100);
            Ui.Kolom(dgv, "Nama_Supplier", "Supplier", null, false, 120);
            if (dgv.Columns.Contains("HargaJual")) dgv.Columns["HargaJual"].DefaultCellStyle.Font = Ui.Tebal;
            Ui.Rapikan(dgv);
        }

        static bool PunyaStok(DataGridViewRow r)
        {
            string tipe = Convert.ToString(r.Cells["Tipe"].Value);
            return tipe != "Jasa" && tipe != "NonInventori";
        }

        // Stok: angka di kiri, tanda Habis / Menipis di kanan bila stok <= Min Stok
        private void GambarStok(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || dgv.Columns[e.ColumnIndex].Name != "Stok") return;
            var row = dgv.Rows[e.RowIndex];
            Ui.LatarSel(dgv, e);
            if (!PunyaStok(row))
            {
                TextRenderer.DrawText(e.Graphics, "tanpa stok", Ui.Kecil, Rectangle.Inflate(e.CellBounds, -6, 0), Ui.Redup,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                e.Handled = true;
                return;
            }
            decimal stok = row.Cells["Stok"].Value is DBNull ? 0 : Convert.ToDecimal(row.Cells["Stok"].Value);
            decimal min = row.Cells["MinStok"].Value is DBNull ? 0 : Convert.ToDecimal(row.Cells["MinStok"].Value);
            Color warna = stok <= 0 ? Ui.Bahaya : (stok <= min ? Ui.Waspada : Ui.Teks);
            var huruf = stok <= min ? Ui.Tebal : Ui.Dasar;
            string teks = Ui.Angka(stok);
            TextRenderer.DrawText(e.Graphics, teks, huruf, Rectangle.Inflate(e.CellBounds, -6, 0), warna,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            int x = e.CellBounds.X + 8 + TextRenderer.MeasureText(e.Graphics, teks, huruf).Width;
            if (stok <= 0) Ui.Badge(e.Graphics, x, e.CellBounds, "Habis", Ui.BahayaBg, Ui.Bahaya);
            else if (stok <= min) Ui.Badge(e.Graphics, x, e.CellBounds, "Menipis", Ui.WaspadaBg, Ui.Waspada);
            e.Handled = true;
        }

        private void Muat()
        {
            string q = @"SELECT i.ID_Item, i.Kode, i.Nama, i.Tipe, i.HargaBeli, i.HargaJual, i.Stok, i.MinStok,
                                i.Satuan, i.Barcode, s.Nama_Supplier
                         FROM Item i LEFT JOIN Supplier s ON s.ID_Supplier = i.ID_Supplier
                         WHERE (i.Nama LIKE @c OR i.Kode LIKE @c OR i.Barcode LIKE @c)" +
                         (chkRestok.Checked ? " AND COALESCE(i.Tipe,'Fisik') NOT IN ('Jasa','NonInventori') AND i.Stok <= i.MinStok" : "") +
                       " ORDER BY i.ID_Item";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;

            int restok = 0;
            foreach (DataRow r in dt.Rows)
            {
                string tipe = Convert.ToString(r["Tipe"]);
                if (tipe == "Jasa" || tipe == "NonInventori") continue;
                if (Convert.ToDecimal(r["Stok"] is DBNull ? 0 : r["Stok"]) <= Convert.ToDecimal(r["MinStok"] is DBNull ? 0 : r["MinStok"])) restok++;
            }
            status.Info.Text = dt.Rows.Count + " barang" + (restok > 0 ? "  ·  " + restok + " perlu restok" : "");

            lblKosong.Visible = dt.Rows.Count == 0;
            if (chkRestok.Checked && txtCari.Text.Trim() == "")
                lblKosong.Text = "Semua stok barang masih di atas batas minimum. Tidak ada yang perlu direstok.";
            else if (txtCari.Text.Trim() == "")
                lblKosong.Text = "Belum ada barang. Tekan Tambah (Ctrl+N) untuk mencatat barang pertama.";
            else
                lblKosong.Text = "Tidak ada barang dengan nama, kode, atau barcode \"" + txtCari.Text.Trim() + "\". Tekan Esc untuk menghapus pencarian.";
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
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Muat();
                Ui.Pilih(dgv, "ID_Item", f.IdTersimpan);
                status.Lapor((id == 0 ? "Ditambahkan: " : "Disimpan: ") + f.NamaTersimpan);
            }
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            string nama = Convert.ToString(dgv.SelectedRows[0].Cells["Nama"].Value);
            long dipakai = Convert.ToInt64(ConnectionManager.Skalar(conn, null, "SELECT COUNT(*) FROM Detail_Transaksi WHERE ID_Item=@p0", id));
            if (dipakai > 0)
            {
                MessageBox.Show(nama + " sudah tercatat di " + dipakai + " baris penjualan, jadi tidak bisa dihapus.\n" +
                                "Riwayat penjualan perlu tetap utuh.",
                                "Tidak bisa dihapus", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Hapus barang \"" + nama + "\"? Data yang dihapus tidak bisa dikembalikan.", "Konfirmasi",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try { ConnectionManager.Jalankan(conn, null, "DELETE FROM Item WHERE ID_Item=@p0", id); }
            catch (SQLiteException) { status.Lapor("Item masih dipakai di Detail_Transaksi.", false); return; }
            Muat();
            status.Lapor("Dihapus: " + nama);
        }
    }
}
