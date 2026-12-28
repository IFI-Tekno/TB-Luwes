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
        private Label lblPoin, lblTotal, lblKembalian;
        private ErrorProvider galat;
        private SQLiteConnection conn;

        // Keadaan lama nota (saat Ubah) untuk menghitung selisih poin pelanggan
        private object pelangganLama;
        private long dipakaiLama, didapatLama;

        public int IdTersimpan;

        public FormTransaksiEntri(int idTransaksi)
        {
            id = idTransaksi;
            Text = id == 0 ? "Tambah Transaksi" : "Ubah Transaksi";
            ClientSize = new Size(560, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Ui.Header(this, Text, "Form entri · tanggal, pelanggan, bayar, diskon", Gambar.Nota);
            galat = Ui.Galat(this);

            txtId = Ui.Txt(this, "Nota", 24, 88, 140); txtId.ReadOnly = true; txtId.TabStop = false;
            Ui.Petunjuk(txtId, "Dibuat otomatis");

            var lTgl = Ui.Field(this, "Tanggal", 24, 122);
            dtpTanggal = new DateTimePicker { Location = new Point(134, 122), Width = 200, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm" };
            dtpTanggal.Enter += (s, e) => { lTgl.ForeColor = Ui.Aksen; lTgl.Font = Ui.Tebal; };
            dtpTanggal.Leave += (s, e) => { lTgl.ForeColor = Ui.Teks; lTgl.Font = Ui.Dasar; };
            Controls.Add(dtpTanggal);

            cboPelanggan = Ui.Cbo(this, "Pelanggan", 24, 156, 220);
            lblPoin = Ui.Hint(this, 24, 182);
            numDiskon = Ui.Num(this, "Diskon", 24, 204, 160, 0, 0, true);
            numBayar = Ui.Num(this, "Bayar", 24, 238, 160, 0, 0, true);
            numPoinDipakai = Ui.Num(this, "Poin Dipakai", 24, 272, 140);

            Ui.Bagian(this, "Ringkasan", 312);
            txtTotal = Ui.Txt(this, "Total", 24, 344, 160); txtTotal.ReadOnly = true; txtTotal.TabStop = false;
            lblTotal = Ui.Hint(this, 24, 370, 410);
            txtKembalian = Ui.Txt(this, "Kembalian", 24, 392, 160); txtKembalian.ReadOnly = true; txtKembalian.TabStop = false;
            lblKembalian = Ui.Hint(this, 24, 418, 410);
            foreach (var t in new[] { txtTotal, txtKembalian })
            {
                t.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
                t.TextAlign = HorizontalAlignment.Right;
                t.BackColor = Color.White;
            }

            numBayar.ValueChanged += (s, e) => Hitung();
            numDiskon.ValueChanged += (s, e) => Hitung();
            numPoinDipakai.ValueChanged += (s, e) => { galat.SetError(numPoinDipakai, ""); Saldo(); };
            cboPelanggan.SelectedIndexChanged += (s, e) => { galat.SetError(numPoinDipakai, ""); Saldo(); Hitung(); };

            var btnHitung = new Button { Text = "Hitung", Location = new Point(360, 342), Width = 90, Height = 28 };
            Ui.Tombol(btnHitung); btnHitung.Click += (s, e) => Hitung();
            Controls.Add(btnHitung);

            var btnSimpan = new Button { Text = "Simpan" };
            var btnBatal = new Button { Text = "Batal" };
            Ui.TombolAksi(this, btnSimpan, btnBatal, 448);
            btnSimpan.Click += Simpan;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            conn = ConnectionManager.Get();
            FormClosed += (s, e) => { try { conn.Close(); conn.Dispose(); } catch { } };

            MuatPelanggan();
            if (id != 0) MuatData();
            Hitung();
            Saldo();
        }

        private void MuatPelanggan()
        {
            var da = new SQLiteDataAdapter("SELECT ID_Pelanggan, Nama, COALESCE(Poin,0) AS Poin FROM Pelanggan ORDER BY Nama", conn);
            var dt = new DataTable();
            da.Fill(dt);
            var row = dt.NewRow();
            row["ID_Pelanggan"] = DBNull.Value;
            row["Nama"] = "(umum)";
            row["Poin"] = 0;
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
                    txtId.Text = Ui.Nota(r["ID_Transaksi"]);
                    dtpTanggal.Value = DateTime.ParseExact(r["Tanggal"].ToString(), "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                    pelangganLama = r["ID_Pelanggan"];
                    dipakaiLama = Convert.ToInt64(r["PoinDipakai"]);
                    didapatLama = Convert.ToInt64(r["PoinDidapat"]);
                    // Pelanggan dipilih lebih dulu (nilai mentah long, cocok dengan tipe kolom combo),
                    // supaya kolom poin tidak direset karena combo masih "(umum)"
                    if (!(pelangganLama is DBNull))
                        cboPelanggan.SelectedValue = pelangganLama;
                    numDiskon.Value = Math.Max(0, Convert.ToDecimal(r["Diskon"]));
                    numBayar.Value = Math.Max(0, Convert.ToDecimal(r["Bayar"]));
                    numPoinDipakai.Value = Math.Max(0, Convert.ToDecimal(r["PoinDipakai"]));
                }
            }
        }

        private object PelangganTerpilih()
        {
            var v = cboPelanggan.SelectedValue;
            return v == null || v is DBNull || v is DataRowView ? null : v;
        }

        private bool SamaDenganLama(object p)
        {
            return p != null && pelangganLama != null && !(pelangganLama is DBNull) && Convert.ToInt64(pelangganLama) == Convert.ToInt64(p);
        }

        // Saldo poin yang boleh dipakai: saldo sekarang + poin yang dulu dipakai nota ini (kalau pelanggannya sama)
        private long SaldoTersedia()
        {
            var p = PelangganTerpilih();
            if (p == null) return 0;
            long saldo = Convert.ToInt64(ConnectionManager.Skalar(conn, null, "SELECT COALESCE(Poin,0) FROM Pelanggan WHERE ID_Pelanggan=@p0", p));
            if (SamaDenganLama(p)) saldo += dipakaiLama;
            return saldo;
        }

        private void Saldo()
        {
            if (PelangganTerpilih() == null)
            {
                lblPoin.Text = "Pembeli umum tidak mengumpulkan poin.";
                lblPoin.ForeColor = Ui.Redup;
                numPoinDipakai.Enabled = false;
                numPoinDipakai.Value = 0;
                return;
            }
            numPoinDipakai.Enabled = true;
            long saldo = SaldoTersedia();
            long sisa = saldo - (long)numPoinDipakai.Value;
            lblPoin.Text = "Saldo poin " + saldo.ToString("#,##0", Ui.Id) + (numPoinDipakai.Value > 0 ? ", sisa " + sisa.ToString("#,##0", Ui.Id) : "") + ".";
            lblPoin.ForeColor = sisa < 0 ? Ui.Bahaya : Ui.Redup;
        }

        // Total dihitung dari Detail_Transaksi (subtotal) dikurangi diskon
        private void Hitung()
        {
            decimal jumlah = 0;
            if (id != 0)
                jumlah = Convert.ToDecimal(ConnectionManager.Skalar(conn, null,
                    "SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id));
            decimal total = jumlah - numDiskon.Value;
            if (total < 0) total = 0;
            decimal kembalian = numBayar.Value - total;
            txtTotal.Text = Ui.Rp(total);
            txtKembalian.Text = kembalian < 0 ? "-" + Ui.Rp(-kembalian) : Ui.Rp(kembalian);
            txtKembalian.ForeColor = kembalian < 0 ? Ui.Bahaya : Ui.Teks;

            if (id == 0 || jumlah == 0)
            {
                lblTotal.Text = "Total terisi setelah barang ditambahkan di Detail Penjualan.";
                lblTotal.ForeColor = Ui.Redup;
            }
            else
            {
                long poin = ConnectionManager.PoinDari(total, PelangganTerpilih());
                lblTotal.Text = "Belanja " + Ui.Rp(jumlah) + (numDiskon.Value > 0 ? " − diskon " + Ui.Rp(numDiskon.Value) : "") +
                                (PelangganTerpilih() != null ? "  ·  dapat " + poin + " poin" : "");
                lblTotal.ForeColor = Ui.Redup;
            }

            if (total > 0 && kembalian < 0) { lblKembalian.Text = "Uang bayar kurang " + Ui.Rp(-kembalian) + "."; lblKembalian.ForeColor = Ui.Bahaya; }
            else if (total > 0) { lblKembalian.Text = kembalian == 0 ? "Uang pas." : "Kembalikan " + Ui.Rp(kembalian) + " ke pembeli."; lblKembalian.ForeColor = Ui.Sukses; }
            else { lblKembalian.Text = ""; }
        }

        private void Simpan(object sender, EventArgs e)
        {
            galat.Clear();
            Hitung();
            decimal jumlah = id == 0 ? 0 : Convert.ToDecimal(ConnectionManager.Skalar(conn, null,
                "SELECT COALESCE(SUM(Subtotal),0) FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id));
            decimal total = Math.Max(0, jumlah - numDiskon.Value);
            decimal bayar = numBayar.Value;
            decimal kembalian = bayar - total;
            object pelanggan = PelangganTerpilih();
            long dipakai = (long)numPoinDipakai.Value;
            long didapat = ConnectionManager.PoinDari(total, pelanggan);

            if (total > 0 && bayar < total) { Ui.Salah(galat, numBayar, "Uang bayar kurang " + Ui.Rp(total - bayar) + "."); return; }
            if (dipakai > SaldoTersedia()) { Ui.Salah(galat, numPoinDipakai, "Poin dipakai melebihi saldo pelanggan."); return; }

            // Satu transaksi database: simpan nota dan sesuaikan saldo poin pelanggan lama/baru
            using (var tx = conn.BeginTransaction())
            {
                try
                {

                    var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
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
                    cmd.Parameters.AddWithValue("@tgl", dtpTanggal.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@tot", (double)total);
                    cmd.Parameters.AddWithValue("@byr", (double)bayar);
                    cmd.Parameters.AddWithValue("@kmb", (double)kembalian);
                    cmd.Parameters.AddWithValue("@dsk", (double)numDiskon.Value);
                    cmd.Parameters.AddWithValue("@pd", dipakai);
                    cmd.Parameters.AddWithValue("@pg", didapat); // 1 poin per 10.000
                    cmd.Parameters.AddWithValue("@plg", pelanggan ?? DBNull.Value);
                    cmd.ExecuteNonQuery();

                    IdTersimpan = id != 0 ? id : Convert.ToInt32(ConnectionManager.Skalar(conn, tx, "SELECT last_insert_rowid()"));
                    // Selisih poin dihitung sekali jalan bila pelanggannya sama; bila pelanggan diganti,
                    // efek nota lama dibatalkan di pelanggan lama lalu efek baru dicatat di pelanggan baru
                    if (id != 0 && SamaDenganLama(pelanggan))
                        ConnectionManager.UbahPoin(conn, tx, pelanggan, (dipakaiLama - didapatLama) + (didapat - dipakai));
                    else
                    {
                        if (id != 0) ConnectionManager.UbahPoin(conn, tx, pelangganLama, dipakaiLama - didapatLama);
                        ConnectionManager.UbahPoin(conn, tx, pelanggan, didapat - dipakai);
                    }
                    tx.Commit();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    MessageBox.Show("Gagal menyimpan nota:\n" + ex.Message, "Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
