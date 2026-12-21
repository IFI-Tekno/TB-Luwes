using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormItemEntri : Form
    {
        private int id;
        private TextBox txtId, txtKode, txtNama, txtSatuan, txtBarcode;
        private ComboBox cboTipe, cboSupplier;
        private NumericUpDown numHargaBeli, numHargaJual, numStok, numMinStok;
        private SQLiteConnection conn;

        public FormItemEntri(int idItem)
        {
            id = idItem;
            Text = id == 0 ? "Tambah Item" : "Ubah Item";
            ClientSize = new Size(560, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "form entri — isi data produk lalu Simpan");

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true;
            txtKode = Ui.Txt(this, "Kode", 24, 122, 160);
            txtNama = Ui.Txt(this, "Nama", 24, 156, 320);
            cboTipe = Ui.Cbo(this, "Tipe", 24, 190, 160);
            cboTipe.Items.AddRange(new object[] { "Fisik", "Rakitan", "NonInventori", "Jasa" });
            cboSupplier = Ui.Cbo(this, "Supplier", 24, 224, 220);
            numHargaBeli = Ui.Num(this, "Harga Beli", 24, 258, 160);
            numHargaJual = Ui.Num(this, "Harga Jual", 24, 292, 160);
            numStok = Ui.Num(this, "Stok", 24, 326, 140, 0, 2);
            numMinStok = Ui.Num(this, "Min Stok", 24, 360, 140, 0, 2);
            txtSatuan = Ui.Txt(this, "Satuan", 24, 394, 140);
            txtBarcode = Ui.Txt(this, "Barcode", 24, 428, 220);

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 476);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };


            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatSupplier();
            if (id != 0) MuatData();
        }

        private void MuatSupplier()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Supplier, Nama_Supplier FROM Supplier ORDER BY Nama_Supplier", conn);
            var dt = new DataTable();
            da.Fill(dt);
            cboSupplier.DataSource = dt;
            cboSupplier.DisplayMember = "Nama_Supplier";
            cboSupplier.ValueMember = "ID_Supplier";
        }

        private void MuatData()
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Item WHERE ID_Item=@id";
            cmd.Parameters.AddWithValue("@id", id);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    txtId.Text = r["ID_Item"].ToString();
                    txtKode.Text = r["Kode"].ToString();
                    txtNama.Text = r["Nama"].ToString();
                    cboTipe.SelectedItem = r["Tipe"].ToString();
                    numHargaBeli.Value = Convert.ToDecimal(r["HargaBeli"]);
                    numHargaJual.Value = Convert.ToDecimal(r["HargaJual"]);
                    numStok.Value = Convert.ToDecimal(r["Stok"]);
                    numMinStok.Value = Convert.ToDecimal(r["MinStok"]);
                    txtSatuan.Text = r["Satuan"].ToString();
                    txtBarcode.Text = r["Barcode"].ToString();
                    if (!r.IsDBNull(r.GetOrdinal("ID_Supplier")))
                        cboSupplier.SelectedValue = Convert.ToInt32(r["ID_Supplier"]);
                }
            }
        }

        private void Simpan(object sender, EventArgs e)
        {
            if (txtNama.Text.Trim() == "") { MessageBox.Show("Nama wajib diisi."); return; }

            var cmd = conn.CreateCommand();
            string sql;
            if (id == 0) sql = "INSERT INTO Item (Kode, Nama, Tipe, HargaBeli, HargaJual, Stok, MinStok, Satuan, Barcode, ID_Supplier) " +
                               "VALUES (@k, @n, @tp, @hb, @hj, @st, @ms, @sat, @bc, @sup)";
            else sql = "UPDATE Item SET Kode=@k, Nama=@n, Tipe=@tp, HargaBeli=@hb, HargaJual=@hj, Stok=@st, MinStok=@ms, " +
                       "Satuan=@sat, Barcode=@bc, ID_Supplier=@sup WHERE ID_Item=@id";
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@k", txtKode.Text.Trim());
            cmd.Parameters.AddWithValue("@n", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("@tp", cboTipe.SelectedItem == null ? "Fisik" : cboTipe.SelectedItem.ToString());
            cmd.Parameters.AddWithValue("@hb", (double)numHargaBeli.Value);
            cmd.Parameters.AddWithValue("@hj", (double)numHargaJual.Value);
            cmd.Parameters.AddWithValue("@st", (double)numStok.Value);
            cmd.Parameters.AddWithValue("@ms", (double)numMinStok.Value);
            cmd.Parameters.AddWithValue("@sat", txtSatuan.Text.Trim());
            cmd.Parameters.AddWithValue("@bc", txtBarcode.Text.Trim());
            cmd.Parameters.AddWithValue("@sup", cboSupplier.SelectedValue ?? DBNull.Value);
            if (id != 0) cmd.Parameters.AddWithValue("@id", id);

            try { cmd.ExecuteNonQuery(); }
            catch (SQLiteException ex)
            {
                MessageBox.Show("Gagal simpan: kode produk mungkin sudah dipakai.\n" + ex.Message);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
