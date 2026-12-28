using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormItemEntri : FormEntri
    {
        private readonly TextBox txtNama;
        private readonly ComboBox cboTipe;
        private readonly NumericUpDown numBeli, numJual;
        private readonly Label lblUntung;
        private readonly PictureBox picFoto;
        private string tipeAwal;
        private string foto;       // nama file foto yang tersimpan
        private string fotoBaru;   // null = tidak diubah, "" = dihapus, selain itu file yang baru dipilih

        public FormItemEntri(int id) : base("Barang", "Item", "ID_Item", id, new Size(740, 590), "gudang")
        {
            Teks("Kode", "Kode", 88, 150, 30).CharacterCasing = CharacterCasing.Upper;
            txtNama = Teks("Nama", "Nama", 122);
            cboTipe = Pilihan("Tipe", "Tipe", 156);
            cboTipe.Items.AddRange(new object[] { "Fisik", "Rakitan", "NonInventori", "Jasa" });
            cboTipe.SelectedIndex = 0;
            var cboSupplier = Pilihan("ID_Supplier", "Supplier", 190);
            cboSupplier.DisplayMember = "Nama";
            cboSupplier.ValueMember = "ID";
            using (var db = new Db())
                cboSupplier.DataSource = db.Tabel("SELECT NULL AS ID, '(tanpa supplier)' AS Nama UNION ALL SELECT ID_Supplier, Nama_Supplier FROM Supplier");
            Teks("Barcode", "Barcode", 224, 220, 50);
            numBeli = Angka("HargaBeli", "Harga beli", 270);
            numJual = Angka("HargaJual", "Harga jual", 304);
            lblUntung = new Label { Location = new Point(300, 307), Size = new Size(200, 22), ForeColor = Ui.Redup };
            Controls.Add(lblUntung);
            Angka("Stok", "Stok", 350, 2);
            Angka("MinStok", "Stok minimum", 384, 2);
            Teks("Satuan", "Satuan", 418, 150, 20);
            Angka("IsiPerSlot", "Isi per slot rak", 452, 2);

            picFoto = new PictureBox { Location = new Point(520, 88), Size = new Size(196, 136), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(picFoto);
            Ui.Tombol(this, "Pilih foto", 520, 232, (s, e) => PilihFoto()).Width = 94;
            Ui.Tombol(this, "Hapus foto", 622, 232, (s, e) => { fotoBaru = ""; TampilkanFoto(); }).Width = 94;

            numBeli.ValueChanged += (s, e) => HitungUntung();
            numJual.ValueChanged += (s, e) => HitungUntung();
            txtNama.TextChanged += (s, e) => TampilkanFoto();
            cboTipe.SelectedIndexChanged += (s, e) => TampilkanFoto();
            TampilkanFoto();
        }

        private void HitungUntung() { lblUntung.Text = "Untung " + Ui.Rp(numJual.Value - numBeli.Value) + " per satuan"; }

        // ---------- Foto ----------
        private void PilihFoto()
        {
            using (var dlg = new OpenFileDialog { Filter = "Gambar|*.jpg;*.jpeg;*.png;*.bmp;*.gif" })
                if (dlg.ShowDialog(this) == DialogResult.OK) { fotoBaru = dlg.FileName; TampilkanFoto(); }
        }

        // Foto bila ada, kalau tidak ilustrasi sesuai nama barang
        private void TampilkanFoto()
        {
            string file = fotoBaru ?? (foto == null ? "" : Path.Combine(GambarBarang.FolderFoto, foto));
            picFoto.Image = GambarBarang.Baca(file) ?? GambarBarang.Ilustrasi(GambarBarang.Kategori(txtNama.Text, cboTipe.Text));
        }

        protected override void Dimuat(Dictionary<string, object> data)
        {
            foto = (string)data["Gambar"];
            tipeAwal = (string)data["Tipe"];
            TampilkanFoto();
        }

        protected override void Periksa(Db db, Dictionary<string, object> data)
        {
            Wajib(data["Nama"] != null, "Nama wajib diisi.");
            Wajib((decimal)data["HargaJual"] > 0, "Harga jual harus lebih dari 0.");
            Wajib(Id == 0 || PunyaStok(tipeAwal) == PunyaStok(cboTipe.Text) || db.Angka("SELECT (SELECT COUNT(*) FROM Detail_Transaksi WHERE ID_Item=@p0) + (SELECT COUNT(*) FROM Detail_Pembelian WHERE ID_Item=@p0)", Id) == 0,
                  "Barang ini sudah punya catatan, jadi tidak bisa diubah antara tipe berstok dan tanpa stok.");
            Wajib(numJual.Value >= numBeli.Value || Ui.Yakin("Harga jual lebih rendah dari harga beli, jadi rugi " + Ui.Rp(numBeli.Value - numJual.Value) + " per satuan. Tetap simpan?"), "Periksa lagi harga jualnya.");
            if (data["Satuan"] == null) data["Satuan"] = "pcs";

            if (string.IsNullOrEmpty(fotoBaru)) { if (fotoBaru == "") data["Gambar"] = null; return; }
            Wajib(new FileInfo(fotoBaru).Length <= GambarBarang.MaksUkuran, "Ukuran foto paling besar 10 MB.");
            Wajib(GambarBarang.Baca(fotoBaru) != null, "File yang dipilih bukan gambar.");
            data["Gambar"] = GambarBarang.SimpanFoto(fotoBaru);
        }

        // Foto lama baru dihapus setelah data tersimpan
        protected override void Tersimpan() { if (fotoBaru != null) GambarBarang.HapusFoto(foto); }

        private static bool PunyaStok(string tipe) { return tipe != "Jasa" && tipe != "NonInventori"; }
    }
}
