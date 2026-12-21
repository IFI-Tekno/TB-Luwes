using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormDetailEntri : Form
    {
        private int id;
        private TextBox txtId, txtSubtotal;
        private ComboBox cboTransaksi, cboItem;
        private NumericUpDown numQty, numHargaSatuan, numDiskonItem;
        private SQLiteConnection conn;

        public FormDetailEntri(int idDetail)
        {
            id = idDetail;
            Text = id == 0 ? "Tambah Detail Transaksi" : "Ubah Detail Transaksi";
            ClientSize = new Size(560, 420);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "form entri — pilih transaksi & item, isi qty");

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true;
            cboTransaksi = Ui.Cbo(this, "Transaksi", 24, 122, 240);
            cboItem = Ui.Cbo(this, "Item", 24, 156, 240);
            numQty = Ui.Num(this, "Qty", 24, 190, 120, 0, 2);
            numHargaSatuan = Ui.Num(this, "Harga Satuan", 24, 224, 160);
            numDiskonItem = Ui.Num(this, "Diskon Item", 24, 258, 160);

            txtSubtotal = Ui.Txt(this, "Subtotal", 24, 292, 160); txtSubtotal.ReadOnly = true;

            numQty.ValueChanged += (s, e) => Hitung();
            numHargaSatuan.ValueChanged += (s, e) => Hitung();
            numDiskonItem.ValueChanged += (s, e) => Hitung();
            cboItem.SelectedIndexChanged += (s, e) =>
            {
                if (cboItem.SelectedValue is DataRowView) return;
                // isi harga satuan otomatis dari Item yang dipilih (kalau masih tambah baru)
                if (id == 0 && cboItem.SelectedValue != null)
                {
                    var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT HargaJual FROM Item WHERE ID_Item=@id";
                    cmd.Parameters.AddWithValue("@id", cboItem.SelectedValue);
                    var v = cmd.ExecuteScalar();
                    if (v != null) numHargaSatuan.Value = Convert.ToDecimal(v);
                }
                Hitung();
            };

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 340);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };


            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatTransaksi();
            MuatItem();
            if (id != 0) MuatData();
            Hitung();
        }

        private void MuatTransaksi()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Transaksi, ID_Transaksi || ' — ' || Tanggal AS Label FROM Transaksi ORDER BY ID_Transaksi DESC", conn);
            var dt = new DataTable();
            da.Fill(dt);
            cboTransaksi.DataSource = dt;
            cboTransaksi.DisplayMember = "Label";
            cboTransaksi.ValueMember = "ID_Transaksi";
        }

        private void MuatItem()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Item, Nama FROM Item ORDER BY Nama", conn);
            var dt = new DataTable();
            da.Fill(dt);
            cboItem.DataSource = dt;
            cboItem.DisplayMember = "Nama";
            cboItem.ValueMember = "ID_Item";
        }

        private void MuatData()
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Detail_Transaksi WHERE ID_Detail=@id";
            cmd.Parameters.AddWithValue("@id", id);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    txtId.Text = r["ID_Detail"].ToString();
                    cboTransaksi.SelectedValue = Convert.ToInt32(r["ID_Transaksi"]);
                    cboItem.SelectedValue = Convert.ToInt32(r["ID_Item"]);
                    numQty.Value = Convert.ToDecimal(r["Qty"]);
                    numHargaSatuan.Value = Convert.ToDecimal(r["HargaSatuan"]);
                    numDiskonItem.Value = Convert.ToDecimal(r["DiskonItem"]);
                }
            }
        }

        private void Hitung()
        {
            decimal sub = numQty.Value * numHargaSatuan.Value - numDiskonItem.Value;
            if (sub < 0) sub = 0;
            txtSubtotal.Text = sub.ToString("0");
        }

        private void Simpan(object sender, EventArgs e)
        {
            if (cboTransaksi.SelectedValue == null || cboItem.SelectedValue == null)
            {
                MessageBox.Show("Pilih transaksi dan item dulu.");
                return;
            }
            Hitung();
            decimal sub = decimal.Parse(txtSubtotal.Text);

            var cmd = conn.CreateCommand();
            if (id == 0)
            {
                cmd.CommandText = @"INSERT INTO Detail_Transaksi (ID_Transaksi, ID_Item, Qty, HargaSatuan, DiskonItem, Subtotal)
                                    VALUES (@trx, @item, @qty, @hrg, @dsk, @sub)";
            }
            else
            {
                cmd.CommandText = @"UPDATE Detail_Transaksi SET ID_Transaksi=@trx, ID_Item=@item, Qty=@qty,
                                    HargaSatuan=@hrg, DiskonItem=@dsk, Subtotal=@sub WHERE ID_Detail=@id";
                cmd.Parameters.AddWithValue("@id", id);
            }
            cmd.Parameters.AddWithValue("@trx", cboTransaksi.SelectedValue);
            cmd.Parameters.AddWithValue("@item", cboItem.SelectedValue);
            cmd.Parameters.AddWithValue("@qty", (double)numQty.Value);
            cmd.Parameters.AddWithValue("@hrg", (double)numHargaSatuan.Value);
            cmd.Parameters.AddWithValue("@dsk", (double)numDiskonItem.Value);
            cmd.Parameters.AddWithValue("@sub", (double)sub);
            cmd.ExecuteNonQuery();

            // Perbarui total transaksi = jumlah subtotal detail - diskon transaksi
            var upd = conn.CreateCommand();
            upd.CommandText = @"UPDATE Transaksi SET Total =
                (SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@trx) - Diskon,
                Kembalian = Bayar - ((SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@trx) - Diskon)
                WHERE ID_Transaksi=@trx";
            upd.Parameters.AddWithValue("@trx", cboTransaksi.SelectedValue);
            upd.ExecuteNonQuery();

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
