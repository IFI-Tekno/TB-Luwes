using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SistemTokoInventori
{
    public class FormBarangEntri : FormEntri
    {
        private readonly TextBox txtNama;
        private readonly PictureBox picFoto;
        private string satuanAwal;
        private string foto;       // nama file foto yang tersimpan
        private string fotoBaru;   // null = tidak diubah, "" = dihapus, selain itu file yang baru dipilih

        public FormBarangEntri(int id) : base("Barang", "Barang", "ID_Barang", id, new Size(740, 470), "gudang")
        {
            Teks("Kode", "Kode", 88, 150, 30).CharacterCasing = CharacterCasing.Upper;
            txtNama = Teks("Nama", "Nama", 122);
            PilihanTabel("ID_Supplier", "Supplier", 156, "SELECT ID_Supplier AS ID, Nama FROM Supplier ORDER BY 2", "(pilih supplier)");
            PilihanTabel("ID_Rak", "Rak", 190, "SELECT ID_Rak AS ID, Kode || '  ' || Nama AS Nama FROM Rak WHERE Jenis = 'Normal' ORDER BY 2", "(pilih rak)");
            Teks("Satuan", "Satuan", 234, 150, 20);
            Angka("HargaBeli", "Harga beli", 268);
            Angka("IsiPerSlot", "Isi per slot rak", 302, 2);
            Angka("MinStok", "Stok minimum", 336, 2);
            Controls.Add(new Label { Text = "Stok diisi lewat menu Keluar Masuk.", Location = new Point(300, 339), AutoSize = true, ForeColor = Ui.Redup });

            picFoto = new PictureBox { Location = new Point(520, 88), Size = new Size(196, 136), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(picFoto);
            Ui.Tombol(this, "Pilih foto", 520, 232, (s, e) => PilihFoto()).Width = 94;
            Ui.Tombol(this, "Hapus foto", 622, 232, (s, e) => { fotoBaru = ""; TampilkanFoto(); }).Width = 94;

            txtNama.TextChanged += (s, e) => TampilkanFoto();
            TampilkanFoto();
        }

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
            picFoto.Image = GambarBarang.Baca(file) ?? GambarBarang.Ilustrasi(GambarBarang.Kategori(txtNama.Text));
        }

        protected override void Dimuat(Dictionary<string, object> data)
        {
            foto = (string)data["Gambar"];
            satuanAwal = (string)data["Satuan"];
            TampilkanFoto();
        }

        protected override void Periksa(Db db, Dictionary<string, object> data)
        {
            Wajib(data["Nama"] != null, "Nama wajib diisi.");
            Wajib(!(data["ID_Supplier"] is DBNull), "Pilih suppliernya dulu.");
            Wajib(!(data["ID_Rak"] is DBNull), "Pilih raknya dulu.");
            Wajib((decimal)data["IsiPerSlot"] >= 1, "Isi per slot minimal 1.");
            if (data["Satuan"] == null) data["Satuan"] = "pcs";
            Wajib(Id == 0 || (string)data["Satuan"] == satuanAwal || db.Angka("SELECT COUNT(*) FROM Mutasi WHERE ID_Barang=@p0", Id) == 0
                  || Ui.Yakin("Satuan diganti dari " + satuanAwal + " menjadi " + data["Satuan"] + ". Angka stok dan catatan lama tidak ikut dihitung ulang. Tetap ganti?"), "Satuan belum diganti.");

            if (string.IsNullOrEmpty(fotoBaru)) { if (fotoBaru == "") data["Gambar"] = null; return; }
            Wajib(new FileInfo(fotoBaru).Length <= GambarBarang.MaksUkuran, "Ukuran foto paling besar 10 MB.");
            Wajib(GambarBarang.Baca(fotoBaru) != null, "File yang dipilih bukan gambar.");
            data["Gambar"] = GambarBarang.SimpanFoto(fotoBaru);
        }

        // Foto lama baru dihapus setelah data tersimpan
        protected override void Tersimpan(Db db) { if (fotoBaru != null) GambarBarang.HapusFoto(foto); }

    }
}
