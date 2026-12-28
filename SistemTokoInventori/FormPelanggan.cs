using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormPelanggan : Form
    {
        private DataGridView dgv;
        private TextBox txtCari;
        private Label lblKosong;
        private Ui.StatusBar status;
        private SQLiteConnection conn;

        public FormPelanggan()
        {
            Text = "TB. Luwes — Pelanggan";
            ClientSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Ui.Header(this, "Pelanggan", "Form list · data pelanggan toko bangunan", Gambar.Pelanggan);

            Controls.Add(new Label { Text = "Cari:", Location = new Point(16, 76), AutoSize = true });
            txtCari = new TextBox { Location = new Point(60, 73), Width = 220 };
            Ui.Petunjuk(txtCari, "Nama atau nomor telepon");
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
            Ui.Kolom(dgv, "ID_Pelanggan", "ID", null, true, 40);
            Ui.Kolom(dgv, "Nama", "Nama", null, false, 160);
            Ui.Kolom(dgv, "Telepon", "Telepon", null, false, 120);
            Ui.Kolom(dgv, "Alamat", "Alamat", null, false, 180);
            Ui.Kolom(dgv, "Poin", "Poin", "#,##0", true, 60);
            Ui.Rapikan(dgv);
        }

        private void Muat()
        {
            string q = "SELECT ID_Pelanggan, Nama, Telepon, Alamat, Poin FROM Pelanggan " +
                       "WHERE Nama LIKE @c OR Telepon LIKE @c ORDER BY ID_Pelanggan";
            var da = new SQLiteDataAdapter(q, conn);
            da.SelectCommand.Parameters.AddWithValue("@c", "%" + txtCari.Text.Trim() + "%");
            var dt = new DataTable();
            da.Fill(dt);
            dgv.DataSource = dt;
            status.Info.Text = dt.Rows.Count + " pelanggan";

            lblKosong.Visible = dt.Rows.Count == 0;
            lblKosong.Text = txtCari.Text.Trim() == ""
                ? "Belum ada pelanggan. Tekan Tambah (Ctrl+N) untuk mendaftarkan yang pertama."
                : "Tidak ada pelanggan dengan nama atau telepon \"" + txtCari.Text.Trim() + "\". Tekan Esc untuk menghapus pencarian.";
        }

        private int IdTerpilih()
        {
            if (dgv.SelectedRows.Count == 0) return 0;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID_Pelanggan"].Value);
        }

        private void BukaEntri(int id)
        {
            var f = new FormPelangganEntri(id);
            f.StartPosition = FormStartPosition.CenterParent;
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Muat();
                Ui.Pilih(dgv, "ID_Pelanggan", f.IdTersimpan);
                status.Lapor((id == 0 ? "Ditambahkan: " : "Disimpan: ") + f.NamaTersimpan);
            }
            f.Dispose();
        }

        private void Hapus()
        {
            int id = IdTerpilih();
            if (id == 0) { MessageBox.Show("Pilih data dulu."); return; }
            string nama = Convert.ToString(dgv.SelectedRows[0].Cells["Nama"].Value);

            // Pelanggan yang sudah punya transaksi tidak boleh dihapus (FK), jelaskan sebelum mencoba
            long nota = Convert.ToInt64(ConnectionManager.Skalar(conn, null,
                "SELECT COUNT(*) FROM Transaksi WHERE ID_Pelanggan=@p0", id));
            if (nota > 0)
            {
                MessageBox.Show(nama + " sudah tercatat di " + nota + " transaksi penjualan, jadi datanya tidak bisa dihapus.\n" +
                                "Hapus dulu transaksinya di menu Penjualan bila memang perlu.",
                                "Tidak bisa dihapus", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Hapus pelanggan \"" + nama + "\"? Data yang dihapus tidak bisa dikembalikan.", "Konfirmasi",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try
            {
                ConnectionManager.Jalankan(conn, null, "DELETE FROM Pelanggan WHERE ID_Pelanggan=@p0", id);
            }
            catch (SQLiteException ex)
            {
                status.Lapor("Gagal menghapus: " + ex.Message, false);
                return;
            }
            Muat();
            status.Lapor("Dihapus: " + nama);
        }
    }
}
