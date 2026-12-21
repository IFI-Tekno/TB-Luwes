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
        private SQLiteConnection conn;

        public FormSupplierEntri(int idSupplier)
        {
            id = idSupplier;
            Text = id == 0 ? "Tambah Supplier" : "Ubah Supplier";
            ClientSize = new Size(460, 310);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "form entri — isi data lalu Simpan");

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true;
            txtNama = Ui.Txt(this, "Nama", 24, 122, 280);
            txtKontak = Ui.Txt(this, "Kontak", 24, 156, 280);
            txtAlamat = Ui.Txt(this, "Alamat", 24, 190, 280);

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 238);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            if (id != 0) MuatData();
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
            if (txtNama.Text.Trim() == "") { MessageBox.Show("Nama supplier wajib diisi."); return; }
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
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
