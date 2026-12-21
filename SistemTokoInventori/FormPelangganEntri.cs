using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormPelangganEntri : Form
    {
        private int id;
        private TextBox txtId, txtNama, txtTelepon, txtAlamat;
        private NumericUpDown numPoin;
        private SQLiteConnection conn;

        public FormPelangganEntri(int idPelanggan)
        {
            id = idPelanggan;
            Text = id == 0 ? "Tambah Pelanggan" : "Ubah Pelanggan";
            ClientSize = new Size(460, 340);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "form entri — isi data lalu Simpan");

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true;
            txtNama = Ui.Txt(this, "Nama", 24, 122, 280);
            txtTelepon = Ui.Txt(this, "Telepon", 24, 156, 280);
            txtAlamat = Ui.Txt(this, "Alamat", 24, 190, 280);
            numPoin = Ui.Num(this, "Poin", 24, 224, 140);

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 268);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };
            if (id != 0) MuatData();
        }

        private void MuatData()
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID_Pelanggan, Nama, Telepon, Alamat, Poin FROM Pelanggan WHERE ID_Pelanggan=@id";
            cmd.Parameters.AddWithValue("@id", id);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    txtId.Text = r["ID_Pelanggan"].ToString();
                    txtNama.Text = r["Nama"].ToString();
                    txtTelepon.Text = r["Telepon"].ToString();
                    txtAlamat.Text = r["Alamat"].ToString();
                    numPoin.Value = Convert.ToDecimal(r["Poin"]);
                }
            }
        }

        private void Simpan(object sender, EventArgs e)
        {
            if (txtNama.Text.Trim() == "") { MessageBox.Show("Nama wajib diisi."); return; }
            var cmd = conn.CreateCommand();
            if (id == 0)
                cmd.CommandText = "INSERT INTO Pelanggan (Nama, Telepon, Alamat, Poin) VALUES (@n, @t, @a, @p)";
            else
            {
                cmd.CommandText = "UPDATE Pelanggan SET Nama=@n, Telepon=@t, Alamat=@a, Poin=@p WHERE ID_Pelanggan=@id";
                cmd.Parameters.AddWithValue("@id", id);
            }
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@t", txtTelepon.Text.Trim());
            cmd.Parameters.AddWithValue("@a", txtAlamat.Text.Trim());
            cmd.Parameters.AddWithValue("@p", (int)numPoin.Value);
            cmd.ExecuteNonQuery();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
