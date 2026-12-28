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
        private Label lblKosong;
        private Ui.StatusBar status;
        private SQLiteConnection conn;

        public FormSupplier()
        {
            Text = "TB. Luwes — Supplier";
            ClientSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Supplier", "Form list · pemasok material bangunan", Gambar.Truk);

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 73), Width = 220 };
            Ui.Petunjuk(txtCari, "Nama supplier atau kontak");
            txtCari.TextChanged += (s, e) => Muat();
            Controls.Add(txtCari);

            var btnTambah = new Button { Text = "Tambah", Location = new Point(300, 70), Width = 90, Height = 30 };
            var btnUbah = new Button { Text = "Ubah", Location = new Point(396, 70), Width = 90, Height = 30 };
            var btnHapus = new Button { Text = "Hapus", Location = new Point(492, 70), Width = 90, Height = 30 };
            Ui.Tombol(btnTambah, true); Ui.Tombol(btnUbah); Ui.TombolHapus(btnHapus);
            btnTambah.Click += (s, e) => BukaEntri(0);
            btnUbah.Click += (s, e) => BukaEntri(IdTerpilih());
            btnHapus.Click += (s, e) => Hapus();
            Controls.Add(btnTambah); Controls.Add(btnUbah); Controls.Add(btnHapus);

            dgv = new DataGridView { Location = new Point(16, 112), Size = new Size(788, 320) };
            Ui.Tabel(dgv);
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
            Ui.Kolom(dgv, "ID_Supplier", "ID", null, false, 40);
            Ui.Kolom(dgv, "Nama_Supplier", "Nama Supplier", null, false, 170);
            Ui.Kolom(dgv, "Kontak", "Kontak", null, false, 120);
            Ui.Kolom(dgv, "Alamat", "Alamat", null, false, 150);
            Ui.Kolom(dgv, "Jumlah_Barang", "Barang dipasok", "#,##0", true, 80);
            Ui.Rapikan(dgv);
        }

        private void Muat()
        {
            string q = "SELECT s.ID_Supplier, s.Nama_Supplier, s.Kontak, s.Alamat, " +
                       "(SELECT COUNT(*) FROM Item i WHERE i.ID_Supplier = s.ID_Supplier) AS Jumlah_Barang FROM Supplier s " +
                       "WHERE s.Nama_Supplier LIKE @c OR s.Kontak LIKE @c ORDER BY s.ID_Supplier";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;
            status.Info.Text = dt.Rows.Count + " supplier";

            lblKosong.Visible = dt.Rows.Count == 0;
            lblKosong.Text = txtCari.Text.Trim() == ""
                ? "Belum ada supplier. Tekan Tambah (Ctrl+N) untuk mencatat pemasok pertama."
                : "Tidak ada supplier yang cocok dengan \"" + txtCari.Text.Trim() + "\". Tekan Esc untuk menghapus pencarian.";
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
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Muat();
                Ui.Pilih(dgv, "ID_Supplier", f.IdTersimpan);
                status.Lapor((id == 0 ? "Ditambahkan: " : "Disimpan: ") + f.NamaTersimpan);
            }
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            string nama = Convert.ToString(dgv.SelectedRows[0].Cells["Nama_Supplier"].Value);
            long barang = Convert.ToInt64(ConnectionManager.Skalar(conn, null, "SELECT COUNT(*) FROM Item WHERE ID_Supplier=@p0", id));
            if (barang > 0)
            {
                MessageBox.Show(nama + " masih memasok " + barang + " barang, jadi tidak bisa dihapus.\n" +
                                "Ganti supplier barang-barang itu dulu di menu Barang.",
                                "Tidak bisa dihapus", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Hapus supplier \"" + nama + "\"? Data yang dihapus tidak bisa dikembalikan.", "Konfirmasi",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try { ConnectionManager.Jalankan(conn, null, "DELETE FROM Supplier WHERE ID_Supplier=@p0", id); }
            catch (SQLiteException) { status.Lapor("Supplier masih dipakai di tabel Item.", false); return; }
            Muat();
            status.Lapor("Dihapus: " + nama);
        }
    }
}
