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
        private Label lblStok, lblSubtotal, lblSatuan;
        private ErrorProvider galat;
        private SQLiteConnection conn;

        // Keadaan lama baris (saat Ubah) supaya stok barang lama bisa dikembalikan
        private object trxLama, itemLama;
        private decimal qtyLama;

        public int IdTersimpan;
        public string NamaTersimpan;

        public FormDetailEntri(int idDetail)
        {
            id = idDetail;
            Text = id == 0 ? "Tambah Detail Transaksi" : "Ubah Detail Transaksi";
            ClientSize = new Size(560, 456);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "Form entri · pilih nota & barang, isi qty", Gambar.Gerobak);
            galat = Ui.Galat(this);

            txtId = Ui.Txt(this, "ID", 24, 88, 140); txtId.ReadOnly = true; txtId.TabStop = false;
            Ui.Petunjuk(txtId, "Dibuat otomatis");
            cboTransaksi = Ui.Cbo(this, "Transaksi", 24, 122, 300);
            cboItem = Ui.Cbo(this, "Item", 24, 156, 300);
            lblStok = Ui.Hint(this, 24, 182);
            numQty = Ui.Num(this, "Qty", 24, 204, 120, 0, 2);
            lblSatuan = new Label { Location = new Point(260, 208), AutoSize = true, ForeColor = Ui.Redup };
            Controls.Add(lblSatuan);
            numHargaSatuan = Ui.Num(this, "Harga Satuan", 24, 238, 160, 0, 0, true);
            numDiskonItem = Ui.Num(this, "Diskon Item", 24, 272, 160, 0, 0, true);

            Ui.Bagian(this, "Ringkasan", 312);
            txtSubtotal = Ui.Txt(this, "Subtotal", 24, 344, 160); txtSubtotal.ReadOnly = true; txtSubtotal.TabStop = false;
            txtSubtotal.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            txtSubtotal.TextAlign = HorizontalAlignment.Right;
            txtSubtotal.BackColor = Color.White;
            lblSubtotal = Ui.Hint(this, 24, 370, 410);

            numQty.ValueChanged += (s, e) => { galat.SetError(numQty, ""); Hitung(); };
            numHargaSatuan.ValueChanged += (s, e) => Hitung();
            numDiskonItem.ValueChanged += (s, e) => { galat.SetError(numDiskonItem, ""); Hitung(); };
            cboItem.SelectedIndexChanged += (s, e) =>
            {
                if (cboItem.SelectedValue is DataRowView) return;
                IsiHarga();
                galat.SetError(numQty, "");
                Hitung();
            };

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 404);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatTransaksi();
            MuatItem();
            if (id != 0) MuatData();
            else
            {
                // Barang pertama langsung terpilih saat form dibuka, jadi harganya diisi di sini juga
                if (numQty.Value == 0) numQty.Value = 1;
                IsiHarga();
            }
            Hitung();
            Shown += (s, e) => (cboTransaksi.Items.Count == 0 ? (Control)cboTransaksi : cboItem).Focus();
        }

        private void MuatTransaksi()
        {
            var da = new SQLiteDataAdapter(
                "SELECT t.ID_Transaksi, '#' || substr('0000' || t.ID_Transaksi, -4) || '  ·  ' || t.Tanggal || '  ·  ' || COALESCE(p.Nama, '(umum)') AS Label " +
                "FROM Transaksi t LEFT JOIN Pelanggan p ON p.ID_Pelanggan = t.ID_Pelanggan ORDER BY t.ID_Transaksi DESC", conn);
            var dt = new DataTable();
            da.Fill(dt);
            cboTransaksi.DataSource = dt;
            cboTransaksi.DisplayMember = "Label";
            cboTransaksi.ValueMember = "ID_Transaksi";
        }

        private void MuatItem()
        {
            // Harga, stok, satuan, dan tipe ikut dimuat supaya petunjuk stok tidak perlu query tambahan
            var da = new SQLiteDataAdapter(
                "SELECT ID_Item, COALESCE(Kode || '  ', '') || Nama AS Label, HargaJual, COALESCE(Stok,0) AS Stok, " +
                "COALESCE(MinStok,0) AS MinStok, COALESCE(Satuan,'') AS Satuan, COALESCE(Tipe,'Fisik') AS Tipe FROM Item ORDER BY Nama", conn);
            var dt = new DataTable();
            da.Fill(dt);
            cboItem.DataSource = dt;
            cboItem.DisplayMember = "Label";
            cboItem.ValueMember = "ID_Item";
        }

        // Isi harga satuan otomatis dari harga jual barang terpilih (hanya saat tambah baru)
        private void IsiHarga()
        {
            var item = ItemTerpilih();
            if (id == 0 && item != null && !(item["HargaJual"] is DBNull))
                numHargaSatuan.Value = Math.Max(0, Convert.ToDecimal(item["HargaJual"]));
        }

        private DataRowView ItemTerpilih()
        {
            return cboItem.SelectedItem as DataRowView;
        }

        static bool PunyaStok(DataRowView item)
        {
            string tipe = Convert.ToString(item["Tipe"]);
            return tipe != "Jasa" && tipe != "NonInventori";
        }

        // Stok yang bisa dijual: stok sekarang + qty lama baris ini bila barangnya sama (saat Ubah)
        private decimal StokTersedia(DataRowView item)
        {
            decimal stok = Convert.ToDecimal(item["Stok"]);
            if (id != 0 && itemLama != null && Convert.ToInt64(itemLama) == Convert.ToInt64(item["ID_Item"])) stok += qtyLama;
            return stok;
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
                    trxLama = r["ID_Transaksi"];
                    itemLama = r["ID_Item"];
                    qtyLama = Convert.ToDecimal(r["Qty"]);
                    // Nilai mentah (long) supaya cocok dengan tipe kolom di combo
                    cboTransaksi.SelectedValue = trxLama;
                    cboItem.SelectedValue = itemLama;
                    numQty.Value = Math.Max(0, qtyLama);
                    numHargaSatuan.Value = Math.Max(0, Convert.ToDecimal(r["HargaSatuan"]));
                    numDiskonItem.Value = Math.Max(0, Convert.ToDecimal(r["DiskonItem"]));
                }
            }
        }

        private void Hitung()
        {
            decimal kotor = numQty.Value * numHargaSatuan.Value;
            decimal sub = kotor - numDiskonItem.Value;
            if (sub < 0) sub = 0;
            txtSubtotal.Text = Ui.Rp(sub);
            lblSubtotal.Text = Ui.Angka(numQty.Value) + " × " + Ui.Rp(numHargaSatuan.Value) +
                               (numDiskonItem.Value > 0 ? " − diskon " + Ui.Rp(numDiskonItem.Value) : "");
            lblSubtotal.ForeColor = numDiskonItem.Value > kotor && kotor > 0 ? Ui.Bahaya : Ui.Redup;
            if (numDiskonItem.Value > kotor && kotor > 0) lblSubtotal.Text = "Diskon lebih besar dari harga barang.";

            var item = ItemTerpilih();
            if (item == null) { lblStok.Text = ""; lblSatuan.Text = ""; return; }
            string sat = Convert.ToString(item["Satuan"]);
            lblSatuan.Text = sat;
            if (!PunyaStok(item)) { lblStok.Text = "Barang tipe " + item["Tipe"] + ", tanpa stok."; lblStok.ForeColor = Ui.Redup; return; }
            decimal ada = StokTersedia(item);
            decimal sisa = ada - numQty.Value;
            string s = (sat == "" ? "" : " " + sat);
            if (sisa < 0) { lblStok.Text = "Stok tersedia " + Ui.Angka(ada) + s + ", kurang " + Ui.Angka(-sisa) + s + "."; lblStok.ForeColor = Ui.Bahaya; }
            else if (sisa <= Convert.ToDecimal(item["MinStok"])) { lblStok.Text = "Stok tersedia " + Ui.Angka(ada) + s + ", sisa " + Ui.Angka(sisa) + s + " setelah ini (menipis)."; lblStok.ForeColor = Ui.Waspada; }
            else { lblStok.Text = "Stok tersedia " + Ui.Angka(ada) + s + ", sisa " + Ui.Angka(sisa) + s + " setelah ini."; lblStok.ForeColor = Ui.Redup; }
        }

        private void Simpan(object sender, EventArgs e)
        {
            galat.Clear();
            if (cboTransaksi.SelectedValue == null || cboItem.SelectedValue == null)
            {
                MessageBox.Show(cboTransaksi.Items.Count == 0 ? "Belum ada nota. Buat dulu di menu Penjualan." : "Pilih transaksi dan item dulu.");
                return;
            }
            var item = ItemTerpilih();
            if (numQty.Value <= 0) { Ui.Salah(galat, numQty, "Qty harus lebih dari 0."); return; }
            if (numDiskonItem.Value > numQty.Value * numHargaSatuan.Value) { Ui.Salah(galat, numDiskonItem, "Diskon lebih besar dari harga barang."); return; }
            if (PunyaStok(item) && numQty.Value > StokTersedia(item))
            {
                Ui.Salah(galat, numQty, "Stok " + item["Label"] + " hanya " + Ui.Angka(StokTersedia(item)) + " " + item["Satuan"] + ".");
                return;
            }
            Hitung();
            decimal sub = Math.Max(0, numQty.Value * numHargaSatuan.Value - numDiskonItem.Value);
            object trxBaru = cboTransaksi.SelectedValue, itemBaru = cboItem.SelectedValue;

            // Satu transaksi database: kembalikan stok lama, simpan baris, kurangi stok baru,
            // lalu hitung ulang total & poin nota (nota lama juga, bila baris dipindah ke nota lain)
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    if (id != 0) ConnectionManager.UbahStok(conn, tx, itemLama, (double)qtyLama);

                    var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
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
                    cmd.Parameters.AddWithValue("@trx", trxBaru);
                    cmd.Parameters.AddWithValue("@item", itemBaru);
                    cmd.Parameters.AddWithValue("@qty", (double)numQty.Value);
                    cmd.Parameters.AddWithValue("@hrg", (double)numHargaSatuan.Value);
                    cmd.Parameters.AddWithValue("@dsk", (double)numDiskonItem.Value);
                    cmd.Parameters.AddWithValue("@sub", (double)sub);
                    cmd.ExecuteNonQuery();
                    IdTersimpan = id != 0 ? id : Convert.ToInt32(ConnectionManager.Skalar(conn, tx, "SELECT last_insert_rowid()"));

                    ConnectionManager.UbahStok(conn, tx, itemBaru, -(double)numQty.Value);
                    ConnectionManager.HitungUlangTransaksi(conn, tx, trxBaru);
                    if (id != 0 && Convert.ToInt64(trxLama) != Convert.ToInt64(trxBaru))
                        ConnectionManager.HitungUlangTransaksi(conn, tx, trxLama);
                    tx.Commit();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    MessageBox.Show("Gagal menyimpan:\n" + ex.Message, "Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            NamaTersimpan = "nota " + Ui.Nota(trxBaru);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
