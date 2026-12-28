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
        private Label lblUntung, lblStok;
        private ErrorProvider galat;
        private SQLiteConnection conn;

        public int IdTersimpan;
        public string NamaTersimpan;

        public FormItemEntri(int idItem)
        {
            id = idItem;
            Text = id == 0 ? "Tambah Item" : "Ubah Item";
            ClientSize = new Size(560, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "Form entri · isi data barang lalu Simpan", Gambar.Bata);
            galat = Ui.Galat(this);

            Ui.Bagian(this, "Identitas barang", 78);
            txtId = Ui.Txt(this, "ID", 24, 110, 140); txtId.ReadOnly = true; txtId.TabStop = false;
            Ui.Petunjuk(txtId, "Dibuat otomatis");
            txtKode = Ui.Txt(this, "Kode", 24, 144, 160);
            Ui.Petunjuk(txtKode, "Kode label rak, boleh kosong");
            txtKode.CharacterCasing = CharacterCasing.Upper;
            txtNama = Ui.Txt(this, "Nama", 24, 178, 320);
            Ui.Petunjuk(txtNama, "Nama barang beserta ukuran");
            cboTipe = Ui.Cbo(this, "Tipe", 24, 212, 160);
            cboTipe.Items.AddRange(new object[] { "Fisik", "Rakitan", "NonInventori", "Jasa" });
            cboTipe.SelectedIndex = 0;
            cboSupplier = Ui.Cbo(this, "Supplier", 24, 246, 220);
            txtBarcode = Ui.Txt(this, "Barcode", 24, 280, 220);
            Ui.Petunjuk(txtBarcode, "Scan atau ketik angka barcode");

            Ui.Bagian(this, "Harga & stok", 322);
            numHargaBeli = Ui.Num(this, "Harga Beli", 24, 354, 160, 0, 0, true);
            numHargaJual = Ui.Num(this, "Harga Jual", 24, 388, 160, 0, 0, true);
            lblUntung = Ui.Hint(this, 24, 414);
            numStok = Ui.Num(this, "Stok", 24, 440, 140, 0, 2);
            numMinStok = Ui.Num(this, "Min Stok", 24, 474, 140, 0, 2);
            lblStok = Ui.Hint(this, 24, 500);
            txtSatuan = Ui.Txt(this, "Satuan", 24, 518, 140);
            Ui.Petunjuk(txtSatuan, "sak, pcs, m3, batang");

            // Hitungan langsung: untung per satuan dan status stok, berubah saat angka diketik
            numHargaBeli.ValueChanged += (s, e) => Perbarui();
            numHargaJual.ValueChanged += (s, e) => Perbarui();
            numStok.ValueChanged += (s, e) => Perbarui();
            numMinStok.ValueChanged += (s, e) => Perbarui();
            txtSatuan.TextChanged += (s, e) => Perbarui();
            cboTipe.SelectedIndexChanged += (s, e) => Perbarui();
            txtNama.TextChanged += (s, e) => galat.SetError(txtNama, "");
            txtKode.TextChanged += (s, e) => galat.SetError(txtKode, "");
            numHargaJual.ValueChanged += (s, e) => galat.SetError(numHargaJual, "");

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 552);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatSupplier();
            if (id != 0) MuatData();
            Perbarui();
            Shown += (s, e) => (id == 0 ? (Control)txtKode : txtNama).Focus();
        }

        private void Perbarui()
        {
            decimal beli = numHargaBeli.Value, jual = numHargaJual.Value;
            string sat = txtSatuan.Text.Trim() == "" ? "satuan" : txtSatuan.Text.Trim();
            if (jual == 0) { lblUntung.Text = "Isi harga jual untuk melihat untung per " + sat + "."; lblUntung.ForeColor = Ui.Redup; }
            else if (jual < beli) { lblUntung.Text = "Harga jual di bawah harga beli: rugi " + Ui.Rp(beli - jual) + " per " + sat + "."; lblUntung.ForeColor = Ui.Bahaya; }
            else
            {
                string persen = beli > 0 ? " (" + ((jual - beli) / beli * 100).ToString("0.#", Ui.Id) + "%)" : "";
                lblUntung.Text = "Untung " + Ui.Rp(jual - beli) + " per " + sat + persen + ".";
                lblUntung.ForeColor = Ui.Sukses;
            }

            string tipe = cboTipe.SelectedItem == null ? "Fisik" : cboTipe.SelectedItem.ToString();
            bool berstok = tipe != "Jasa" && tipe != "NonInventori";
            numStok.Enabled = numMinStok.Enabled = berstok;
            if (!berstok) { lblStok.Text = "Barang tipe " + tipe + " tidak memakai stok."; lblStok.ForeColor = Ui.Redup; }
            else if (numStok.Value <= 0 && id == 0) { lblStok.Text = "Isi jumlah stok awal barang ini."; lblStok.ForeColor = Ui.Redup; }
            else if (numStok.Value <= 0) { lblStok.Text = "Stok habis."; lblStok.ForeColor = Ui.Bahaya; }
            else if (numStok.Value <= numMinStok.Value) { lblStok.Text = "Stok menipis, sudah di batas minimum."; lblStok.ForeColor = Ui.Waspada; }
            else { lblStok.Text = "Stok aman, berkurang otomatis saat terjual."; lblStok.ForeColor = Ui.Redup; }
        }

        private void MuatSupplier()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Supplier, Nama_Supplier FROM Supplier ORDER BY Nama_Supplier", conn);
            var dt = new DataTable();
            da.Fill(dt);
            var row = dt.NewRow();
            row["ID_Supplier"] = DBNull.Value;
            row["Nama_Supplier"] = "(tanpa supplier)";
            dt.Rows.InsertAt(row, 0);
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
                    cboTipe.SelectedItem = r["Tipe"] is DBNull ? "Fisik" : r["Tipe"].ToString();
                    numHargaBeli.Value = Angka(r["HargaBeli"]);
                    numHargaJual.Value = Angka(r["HargaJual"]);
                    numStok.Value = Angka(r["Stok"]);
                    numMinStok.Value = Angka(r["MinStok"]);
                    txtSatuan.Text = r["Satuan"].ToString();
                    txtBarcode.Text = r["Barcode"].ToString();
                    // Nilai mentah dari database (long) supaya cocok dengan tipe kolom di combo
                    if (!r.IsDBNull(r.GetOrdinal("ID_Supplier")))
                        cboSupplier.SelectedValue = r["ID_Supplier"];
                }
            }
        }

        static decimal Angka(object v)
        {
            if (v == null || v is DBNull) return 0;
            return Math.Max(0, Convert.ToDecimal(v));
        }

        private void Simpan(object sender, EventArgs e)
        {
            galat.Clear();
            if (txtNama.Text.Trim() == "") { Ui.Salah(galat, txtNama, "Nama wajib diisi."); return; }
            if (numHargaJual.Value <= 0) { Ui.Salah(galat, numHargaJual, "Harga jual harus lebih dari 0."); return; }

            // Kode boleh kosong; kosong disimpan sebagai NULL supaya UNIQUE tidak bentrok antar barang tanpa kode
            string kode = txtKode.Text.Trim().ToUpperInvariant();
            if (kode != "")
            {
                var pemilik = ConnectionManager.Skalar(conn, null, "SELECT Nama FROM Item WHERE UPPER(Kode)=@p0 AND ID_Item<>@p1", kode, id);
                if (pemilik != null)
                {
                    Ui.Salah(galat, txtKode, "Kode " + kode + " sudah dipakai " + pemilik + ".");
                    return;
                }
            }

            var cmd = conn.CreateCommand();
            string sql;
            if (id == 0) sql = "INSERT INTO Item (Kode, Nama, Tipe, HargaBeli, HargaJual, Stok, MinStok, Satuan, Barcode, ID_Supplier) " +
                               "VALUES (@k, @n, @tp, @hb, @hj, @st, @ms, @sat, @bc, @sup)";
            else sql = "UPDATE Item SET Kode=@k, Nama=@n, Tipe=@tp, HargaBeli=@hb, HargaJual=@hj, Stok=@st, MinStok=@ms, " +
                       "Satuan=@sat, Barcode=@bc, ID_Supplier=@sup WHERE ID_Item=@id";
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@k", kode == "" ? (object)DBNull.Value : kode);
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
            IdTersimpan = id != 0 ? id : Convert.ToInt32(ConnectionManager.Skalar(conn, null, "SELECT last_insert_rowid()"));
            NamaTersimpan = txtNama.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
