using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormSupplierEntri : Form
    {
        private int id;
        private TextBox txtId, txtNama, txtKontak, txtAlamat;
        private ErrorProvider galat;
        private SQLiteConnection conn;

        public int IdTersimpan;
        public string NamaTersimpan;

        public FormSupplierEntri(int idSupplier)
        {
            id = idSupplier;
            Text = id == 0 ? "Tambah Supplier" : "Ubah Supplier";
            ClientSize = new Size(460, 300);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "Form entri · isi data lalu Simpan", Gambar.Truk);
            galat = Ui.Galat(this);

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true; txtId.TabStop = false;
            Ui.Petunjuk(txtId, "Dibuat otomatis");
            txtNama = Ui.Txt(this, "Nama", 24, 122, 280);
            Ui.Petunjuk(txtNama, "Nama perusahaan atau toko pemasok");
            txtKontak = Ui.Txt(this, "Kontak", 24, 156, 280);
            Ui.Petunjuk(txtKontak, "Nomor telepon atau nama sales");
            txtAlamat = Ui.Txt(this, "Alamat", 24, 190, 280);
            Ui.Petunjuk(txtAlamat, "Kota asal pemasok");
            txtNama.TextChanged += (s, e) => galat.SetError(txtNama, "");

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 242);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            if (id != 0) MuatData();
            Shown += (s, e) => txtNama.Focus();
        }

        private void MuatData()
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID_Supplier, Nama_Supplier, Kontak, Alamat FROM Supplier WHERE ID_Supplier=@id";
            cmd.Parameters.AddWithValue("@id", id);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    txtId.Text = r["ID_Supplier"].ToString();
                    txtNama.Text = r["Nama_Supplier"].ToString();
                    txtKontak.Text = r["Kontak"].ToString();
                    txtAlamat.Text = r["Alamat"].ToString();
                }
            }
        }

        private void Simpan(object sender, EventArgs e)
        {
            galat.Clear();
            if (txtNama.Text.Trim() == "") { Ui.Salah(galat, txtNama, "Nama supplier wajib diisi."); return; }
            var cmd = conn.CreateCommand();
            if (id == 0)
                cmd.CommandText = "INSERT INTO Supplier (Nama_Supplier, Kontak, Alamat) VALUES (@n, @k, @a)";
            else
            {
                cmd.CommandText = "UPDATE Supplier SET Nama_Supplier=@n, Kontak=@k, Alamat=@a WHERE ID_Supplier=@id";
                cmd.Parameters.AddWithValue("@id", id);
            }
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@k", txtKontak.Text.Trim());
            cmd.Parameters.AddWithValue("@a", txtAlamat.Text.Trim());
            cmd.ExecuteNonQuery();

            IdTersimpan = id != 0 ? id : Convert.ToInt32(ConnectionManager.Skalar(conn, null, "SELECT last_insert_rowid()"));
            NamaTersimpan = txtNama.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
