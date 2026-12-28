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
        private ErrorProvider galat;
        private SQLiteConnection conn;

        // Dibaca form list untuk memilih baris yang baru disimpan
        public int IdTersimpan;
        public string NamaTersimpan;

        public FormPelangganEntri(int idPelanggan)
        {
            id = idPelanggan;
            Text = id == 0 ? "Tambah Pelanggan" : "Ubah Pelanggan";
            ClientSize = new Size(460, 340);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "Form entri · isi data lalu Simpan", Gambar.Pelanggan);
            galat = Ui.Galat(this);

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true; txtId.TabStop = false;
            Ui.Petunjuk(txtId, "Dibuat otomatis");
            txtNama = Ui.Txt(this, "Nama", 24, 122, 280);
            Ui.Petunjuk(txtNama, "Nama lengkap pelanggan");
            txtTelepon = Ui.Txt(this, "Telepon", 24, 156, 280);
            Ui.Petunjuk(txtTelepon, "Nomor HP yang bisa dihubungi");
            txtAlamat = Ui.Txt(this, "Alamat", 24, 190, 280);
            Ui.Petunjuk(txtAlamat, "Kota atau alamat kirim");
            numPoin = Ui.Num(this, "Poin", 24, 224, 140);
            Ui.Hint(this, 24, 250).Text = "Bertambah otomatis 1 poin tiap Rp 10.000 belanja.";

            txtNama.TextChanged += (s, e) => galat.SetError(txtNama, "");
            txtTelepon.KeyPress += (s, e) =>
            {
                // Telepon hanya angka, spasi, +, dan tanda hubung
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && "+- ".IndexOf(e.KeyChar) < 0) e.Handled = true;
            };

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 284);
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
                    numPoin.Value = Math.Max(0, Convert.ToDecimal(r["Poin"] is DBNull ? 0 : r["Poin"]));
                }
            }
        }

        private void Simpan(object sender, EventArgs e)
        {
            galat.Clear();
            if (txtNama.Text.Trim() == "") { Ui.Salah(galat, txtNama, "Nama wajib diisi."); return; }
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

            IdTersimpan = id != 0 ? id : Convert.ToInt32(ConnectionManager.Skalar(conn, null, "SELECT last_insert_rowid()"));
            NamaTersimpan = txtNama.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
