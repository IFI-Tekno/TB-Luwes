using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormTransaksiEntri : Form
    {
        private int id;
        private TextBox txtId, txtTotal, txtKembalian;
        private DateTimePicker dtpTanggal;
        private ComboBox cboPelanggan;
        private NumericUpDown numDiskon, numBayar, numPoinDipakai;
        private SQLiteConnection conn;

        public FormTransaksiEntri(int idTransaksi)
        {
            id = idTransaksi;
            Text = id == 0 ? "Tambah Transaksi" : "Ubah Transaksi";
            ClientSize = new Size(560, 460);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "form entri — tanggal, pelanggan, bayar, diskon");

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true;

            Ui.Field(this, "Tanggal", 24, 122);
            dtpTanggal = new DateTimePicker { Location = new Point(134, 118), Width = 200, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm" };
            Controls.Add(dtpTanggal);

            cboPelanggan = Ui.Cbo(this, "Pelanggan", 24, 156, 220);
            numDiskon = Ui.Num(this, "Diskon", 24, 190, 160);
            numBayar = Ui.Num(this, "Bayar", 24, 224, 160);
            numPoinDipakai = Ui.Num(this, "Poin Dipakai", 24, 258, 140);

            txtTotal = Ui.Txt(this, "Total", 24, 292, 160); txtTotal.ReadOnly = true;
            txtKembalian = Ui.Txt(this, "Kembalian", 24, 326, 160); txtKembalian.ReadOnly = true;

            numBayar.ValueChanged += (s, e) => Hitung();
            numDiskon.ValueChanged += (s, e) => Hitung();

            var btnHitung = new Button { Text = "Hitung", Location = new Point(360, 290), Width = 90, Height = 28 };
            Ui.Tombol(btnHitung); btnHitung.Click += (s, e) => Hitung();
            Controls.Add(btnHitung);

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 400);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };


            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatPelanggan();
            if (id != 0) MuatData();
            else Hitung();
        }

        private void MuatPelanggan()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Pelanggan, Nama FROM Pelanggan ORDER BY Nama", conn);
            var dt = new DataTable();
            da.Fill(dt);
            var row = dt.NewRow();
            row["ID_Pelanggan"] = DBNull.Value;
            row["Nama"] = "(umum)";
            dt.Rows.InsertAt(row, 0);
            cboPelanggan.DataSource = dt;
            cboPelanggan.DisplayMember = "Nama";
            cboPelanggan.ValueMember = "ID_Pelanggan";
        }

        private void MuatData()
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Transaksi WHERE ID_Transaksi=@id";
            cmd.Parameters.AddWithValue("@id", id);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    txtId.Text = r["ID_Transaksi"].ToString();
                    dtpTanggal.Value = Convert.ToDateTime(r["Tanggal"]);
                    numDiskon.Value = Convert.ToDecimal(r["Diskon"]);
                    numBayar.Value = Convert.ToDecimal(r["Bayar"]);
                    numPoinDipakai.Value = Convert.ToDecimal(r["PoinDipakai"]);
                    if (!r.IsDBNull(r.GetOrdinal("ID_Pelanggan")))
                        cboPelanggan.SelectedValue = Convert.ToInt32(r["ID_Pelanggan"]);
                    txtTotal.Text = Convert.ToDecimal(r["Total"]).ToString("0");
                    txtKembalian.Text = Convert.ToDecimal(r["Kembalian"]).ToString("0");
                }
            }
        }

        // Total dihitung dari Detail_Transaksi (subtotal) dikurangi diskon
        private void Hitung()
        {
            decimal total = 0;
            if (id != 0)
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@id";
                cmd.Parameters.AddWithValue("@id", id);
                total = Convert.ToDecimal(cmd.ExecuteScalar());
            }
            total -= numDiskon.Value;
            if (total < 0) total = 0;
            decimal kembalian = numBayar.Value - total;
            txtTotal.Text = total.ToString("0");
            txtKembalian.Text = kembalian.ToString("0");
        }

        private void Simpan(object sender, EventArgs e)
        {
            Hitung();
            decimal total = decimal.Parse(txtTotal.Text);
            decimal bayar = numBayar.Value;
            decimal kembalian = bayar - total;

            var cmd = conn.CreateCommand();
            if (id == 0)
            {
                cmd.CommandText = @"INSERT INTO Transaksi (Tanggal, Total, Bayar, Kembalian, Diskon, PoinDipakai, PoinDidapat, ID_Pelanggan)
                                    VALUES (@tgl, @tot, @byr, @kmb, @dsk, @pd, @pg, @plg)";
            }
            else
            {
                cmd.CommandText = @"UPDATE Transaksi SET Tanggal=@tgl, Total=@tot, Bayar=@byr, Kembalian=@kmb,
                                    Diskon=@dsk, PoinDipakai=@pd, PoinDidapat=@pg, ID_Pelanggan=@plg
                                    WHERE ID_Transaksi=@id";
                cmd.Parameters.AddWithValue("@id", id);
            }
            cmd.Parameters.AddWithValue("@tgl", dtpTanggal.Value.ToString("yyyy-MM-dd HH:mm"));
            cmd.Parameters.AddWithValue("@tot", (double)total);
            cmd.Parameters.AddWithValue("@byr", (double)bayar);
            cmd.Parameters.AddWithValue("@kmb", (double)kembalian);
            cmd.Parameters.AddWithValue("@dsk", (double)numDiskon.Value);
            cmd.Parameters.AddWithValue("@pd", (int)numPoinDipakai.Value);
            cmd.Parameters.AddWithValue("@pg", (int)(total / 10000)); // 1 poin per 10.000
            cmd.Parameters.AddWithValue("@plg", cboPelanggan.SelectedValue ?? DBNull.Value);

            cmd.ExecuteNonQuery();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
