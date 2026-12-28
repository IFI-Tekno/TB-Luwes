using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    // Pola "Form Entri" untuk semua data. Setiap isian dibuat bersama nama kolomnya, misalnya Teks("Alamat", "Alamat", 152),
    // jadi memuat dan menyimpan bisa dilakukan otomatis di sini. Kelas turunan hanya menyusun isian dan memeriksanya.
    public abstract class FormEntri : Form
    {
        private readonly string tabel, kolomId;
        private readonly Dictionary<string, Control> isian = new Dictionary<string, Control>();   // nama kolom -> kontrol
        private readonly Label lblGalat = new Label { ForeColor = Ui.Bahaya, Font = Ui.Tebal, AutoSize = false };

        private string awal;   // isi form saat dibuka, untuk tahu apakah ada yang diubah

        public int Id { get; private set; }   // 0 = data baru

        // Diisi turunan: lempar SalahIsian bila ada yang keliru, atau tambahkan kolom ke data
        protected virtual void Periksa(Db db, Dictionary<string, object> data) { }
        // Dipanggil setelah data benar-benar tersimpan
        protected virtual void Tersimpan(Db db) { }
        // Dipanggil setelah data lama dimuat ke isian
        protected virtual void Dimuat(Dictionary<string, object> data) { }

        protected FormEntri(string judul, string tabel, string kolomId, int id, Size ukuran, string ilustrasi)
        {
            this.tabel = tabel; this.kolomId = kolomId; Id = id;
            Text = (id == 0 ? "Tambah " : "Ubah ") + judul;
            ClientSize = ukuran;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            Ui.Header(this, Text, "Enter simpan, Esc batal", ilustrasi);

            int y = ukuran.Height - 48;
            lblGalat.SetBounds(24, y - 34, ukuran.Width - 48, 32);
            Controls.Add(lblGalat);
            AcceptButton = Ui.Tombol(this, "Simpan", ukuran.Width - 232, y, (s, e) => Simpan(), true);
            CancelButton = Ui.Tombol(this, "Batal", ukuran.Width - 124, y, (s, e) => Close());
            Load += (s, e) => { Muat(); awal = Cap(); };
            FormClosing += (s, e) => { if (DialogResult != DialogResult.OK && awal != null && Cap() != awal && !Ui.Yakin("Perubahan belum disimpan. Tutup dan buang perubahannya?")) e.Cancel = true; };
        }

        // ---------- Membuat isian: label di kiri, kontrol di kanan ----------
        protected TextBox Teks(string kolom, string label, int y, int lebar = 300, int maks = 100) { return Tambah(new TextBox { MaxLength = maks }, kolom, label, y, lebar); }

        protected NumericUpDown Angka(string kolom, string label, int y, int desimal = 0)
        {
            return Tambah(new NumericUpDown { Maximum = 999999999, DecimalPlaces = desimal, ThousandsSeparator = true }, kolom, label, y, 150);
        }

        protected DateTimePicker Tanggal(string kolom, string label, int y)
        {
            return Tambah(new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy  HH:mm" }, kolom, label, y, 180);
        }

        // Pilihan tetap, misalnya Aktif / Nonaktif
        protected ComboBox Pilihan(string kolom, string label, int y, params object[] isi)
        {
            var c = Tambah(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, kolom, label, y, 260);
            c.Items.AddRange(isi);
            if (isi.Length > 0) c.SelectedIndex = 0;
            return c;
        }

        // Pilihan dari tabel lain (kolom ID dan Nama), diawali baris kosong
        protected void PilihanTabel(string kolom, string label, int y, string sql, string kosong)
        {
            var c = Tambah(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Nama", ValueMember = "ID" }, kolom, label, y, 260);
            using (var db = new Db())
                c.DataSource = db.Tabel("SELECT NULL AS ID, '" + kosong + "' AS Nama UNION ALL SELECT * FROM (" + sql + ")");
        }

        private T Tambah<T>(T kontrol, string kolom, string label, int y, int lebar) where T : Control
        {
            isian[kolom] = kontrol;
            return Bebas(kontrol, label, y, lebar);
        }

        // Isian yang tidak langsung disimpan ke kolom, misalnya sandi
        protected T Bebas<T>(T kontrol, string label, int y, int lebar) where T : Control
        {
            Controls.Add(new Label { Text = label, Location = new Point(24, y + 3), Size = new Size(108, 22) });
            kontrol.SetBounds(134, y, lebar, 24);
            kontrol.MouseWheel += (s, e) => ((HandledMouseEventArgs)e).Handled = true;   // roda mouse tidak mengganti pilihan tanpa sengaja
            Controls.Add(kontrol);
            return kontrol;
        }

        // ---------- Memuat dan menyimpan ----------
        private void Muat()
        {
            if (Id == 0) return;
            Dictionary<string, object> data;
            using (var db = new Db()) data = db.Satu("SELECT * FROM " + tabel + " WHERE " + kolomId + "=@p0", Id);
            if (data == null)
            {
                MessageBox.Show("Data ini sudah dihapus.", Text);
                BeginInvoke((Action)Close);
                return;
            }
            foreach (var i in isian) Tulis(i.Value, data[i.Key]);
            Dimuat(data);
        }

        private void Simpan()
        {
            try
            {
                using (var db = new Db())
                {
                    var data = isian.ToDictionary(i => i.Key, i => Baca(i.Value));
                    Periksa(db, data);
                    Id = (int)db.Simpan(tabel, kolomId, Id, data);
                    Tersimpan(db);
                }
                DialogResult = DialogResult.OK;   // menutup form
            }
            catch (Exception ex) { lblGalat.Text = Galat.Pesan(ex); }   // termasuk pesan dari trigger SQLite (Aturan.cs)
        }

        private string Cap() { return string.Join("|", isian.Values.Select(Baca)); }

        private static object Baca(Control c)
        {
            if (c is NumericUpDown) return ((NumericUpDown)c).Value;
            if (c is DateTimePicker) return Ui.Waktu(((DateTimePicker)c).Value);
            if (c is ComboBox) return ((ComboBox)c).DataSource == null ? ((ComboBox)c).SelectedItem : ((ComboBox)c).SelectedValue;
            string teks = Rapikan(c.Text);
            return teks == "" ? null : teks;   // kosong disimpan sebagai NULL
        }

        // "Semen  50kg" dan "Semen 50kg" + karakter tak kasat mata dianggap sama: karakter itu dibuang, spasi ganda menjadi satu
        private static string Rapikan(string s)
        {
            return Regex.Replace(Regex.Replace(s, "[\u200B-\u200F\u202A-\u202E\u2060\uFEFF]", ""), "\\s+", " ").Trim();
        }

        private static void Tulis(Control c, object nilai)
        {
            if (nilai == null) return;
            if (c is NumericUpDown) ((NumericUpDown)c).Value = Math.Min(((NumericUpDown)c).Maximum, Math.Max(0, Convert.ToDecimal(nilai)));
            else if (c is DateTimePicker) ((DateTimePicker)c).Value = Ui.Waktu((string)nilai);
            else if (c is ComboBox && ((ComboBox)c).DataSource != null) ((ComboBox)c).SelectedValue = nilai;
            else if (c is ComboBox) ((ComboBox)c).SelectedItem = nilai;
            else c.Text = nilai.ToString();
        }

        protected static void Wajib(bool syarat, string pesan) { if (!syarat) throw new SalahIsian(pesan); }
    }
}
