using System;
using System.Collections.Generic;
using System.Linq;

namespace SistemTokoInventori
{
    // Satu catatan keluar masuk
    public class Catatan { public string Jenis, Alasan, Keterangan; public long IdBarang; public decimal Jumlah; }

    // Semua aturan gudang ada di sini. Form dan halaman web hanya memanggilnya.
    public static class Gudang
    {
        public const int Waspada = 90;                                       // peringatan mulai 90%, batas keras 100%
        public const long MaksHarga = 1000000000, MaksJumlah = 1000000;      // batas wajar, supaya kelebihan nol ketahuan

        // Lima jenis mutasi dan pengaruhnya (dihitung di view v_Mutasi):
        //                          stok di rak   bad stock
        //   Masuk                      +
        //   Keluar                     -
        //   Masuk cacat                              +        barang dari supplier sudah cacat
        //   Pindah ke bad stock        -             +        barang di rak ternyata cacat atau rusak
        //   Keluar bad stock                         -        diretur atau dimusnahkan
        public const string Masuk = "Masuk", Keluar = "Keluar", MasukCacat = "Masuk cacat", Pindah = "Pindah ke bad stock", KeluarBad = "Keluar bad stock";

        public static readonly Dictionary<string, string[]> Alasan = new Dictionary<string, string[]>
        {
            { Masuk, new[] { "Pembelian", "Stok awal", "Koreksi" } },
            { Keluar, new[] { "Terjual", "Dipakai sendiri", "Hilang", "Koreksi" } },
            { MasukCacat, new[] { "Cacat dari supplier" } },
            { Pindah, new[] { "Cacat dari supplier", "Rusak di gudang" } },
            { KeluarBad, new[] { "Retur ke supplier", "Dimusnahkan", "Koreksi" } },
        };

        public static string Sekarang { get { return Ui.Waktu(DateTime.Now); } }
        private static void Wajib(bool syarat, string pesan) { if (!syarat) throw new SalahIsian(pesan); }

        // ---------- Mencatat keluar masuk ----------
        // Beberapa catatan disimpan sekaligus, misalnya 100 sak datang: 95 Masuk dan 5 Masuk cacat
        public static void Catat(Db db, List<Catatan> isi)
        {
            Wajib(isi.Count > 0, "Isi jumlahnya dulu.");
            db.Transaksi(() =>
            {
                foreach (var c in isi)
                {
                    Periksa(db, c.Jenis, c.IdBarang, c.Jumlah);
                    db.Simpan("Mutasi", "ID_Mutasi", 0, new Dictionary<string, object>
                    {
                        { "Tanggal", Sekarang }, { "Jenis", c.Jenis }, { "Jumlah", c.Jumlah }, { "Alasan", c.Alasan },
                        { "Catatan", c.Keterangan == "" ? null : c.Keterangan }, { "ID_Barang", c.IdBarang }, { "ID_Pengguna", Akun.Id },
                    });
                }
            });
        }

        // Dipanggil sebelum mutasi disimpan: stok cukup dan rak masih muat. Trigger di Aturan.cs memeriksanya sekali lagi.
        // idLama = mutasi yang sedang diubah; pengaruh lamanya dianggap tidak ada.
        public static void Periksa(Db db, string jenis, long idBarang, decimal jumlah, long idLama = 0)
        {
            var b = db.Satu("SELECT * FROM v_Barang WHERE id=@p0", idBarang);
            Wajib(b != null, "Pilih barangnya dulu.");
            Wajib(jenis != null && Alasan.ContainsKey(jenis), "Pilih jenisnya dulu.");
            Wajib(jumlah > 0, "Jumlah harus lebih dari 0.");
            Wajib(jumlah == Math.Round(jumlah, 2), "Jumlah paling banyak 2 angka di belakang koma.");
            Wajib(jumlah <= MaksJumlah, "Jumlah terlalu besar. Periksa lagi jumlah nolnya.");


            // Jam laptop mundur membuat urutan catatan kacau, jadi diberi tahu sebelum mencatat yang baru
            string terakhir = (string)db.Satu("SELECT MAX(Tanggal) AS t FROM Mutasi")["t"];
            Wajib(idLama != 0 || terakhir == null || string.CompareOrdinal(terakhir, Sekarang) <= 0, "Ada catatan bertanggal " + terakhir + ", padahal jam laptop " + Sekarang + ". Betulkan jam laptop, atau betulkan catatan itu.");

            var lama = db.Satu("SELECT COALESCE(SUM(baik), 0) AS baik, COALESCE(SUM(cacat), 0) AS cacat FROM v_Mutasi WHERE id=@p0 AND idBarang=@p1", idLama, idBarang);
            decimal stok = Desimal(b["stok"]) - Desimal(lama["baik"]), cacat = Desimal(b["cacat"]) - Desimal(lama["cacat"]);

            if (jenis == Keluar || jenis == Pindah) Wajib(jumlah <= stok, "Stok " + b["nama"] + " tinggal " + Ui.Angka(stok) + " " + b["satuan"] + ".");
            if (jenis == KeluarBad) Wajib(jumlah <= cacat, "Bad stock " + b["nama"] + " tinggal " + Ui.Angka(cacat) + " " + b["satuan"] + ".");
            if (jenis == Masuk) Muat(db, b, "id=" + b["idRak"], stok, jumlah, (long)b["slot"]);
            if (jenis == MasukCacat || jenis == Pindah) Muat(db, b, "jenis='Bad stock'", cacat, jumlah, (long)b["slotCacat"]);
        }

        // Rak tidak boleh lebih dari 100%
        private static void Muat(Db db, Dictionary<string, object> b, string rakMana, decimal ada, decimal tambah, long slotSekarang)
        {
            var rak = db.Satu("SELECT * FROM v_Rak WHERE " + rakMana);
            long sisa = (long)rak["kapasitas"] - Convert.ToInt64(rak["terisi"]) + slotSekarang;    // slot yang boleh dipakai barang ini
            decimal isi = Desimal(b["isiPerSlot"]), muat = Math.Max(0, sisa * isi - ada);
            Wajib(Math.Ceiling((ada + tambah) / isi) <= sisa,
                  rak["nama"] + " (" + rak["kode"] + ") tidak muat. " + (muat == 0 ? "Raknya sudah penuh 100%." : "Paling banyak " + Ui.Angka(muat) + " " + b["satuan"] + " lagi sampai 100%."));
        }

        // Rak yang isinya 90% atau lebih
        public static List<string> Peringatan(Db db)
        {
            return db.Daftar("SELECT * FROM v_Rak WHERE terisi * 100 >= kapasitas * " + Waspada + " ORDER BY terisi * 1.0 / kapasitas DESC")
                .Select(r => r["nama"] + " (" + r["kode"] + ") terisi " + Convert.ToInt64(r["terisi"]) * 100 / (long)r["kapasitas"] + "%").ToList();
        }

        // ---------- Hapus: hanya pemilik, dan ditolak bila masih dipakai ----------
        public static void HapusSupplier(Db db, long id)
        {
            Kosong(db, "Barang WHERE ID_Supplier", id, "Supplier ini masih memasok barang, jadi tidak bisa dihapus.");
            Hapus(db, "Supplier", "ID_Supplier", id);
        }

        public static void HapusRak(Db db, long id)
        {
            Kosong(db, "Barang WHERE ID_Rak", id, "Rak ini masih berisi barang, jadi tidak bisa dihapus.");
            Hapus(db, "Rak", "ID_Rak", id);
        }

        public static void HapusBarang(Db db, long id)
        {
            Kosong(db, "Mutasi WHERE ID_Barang", id, "Barang ini sudah punya catatan keluar masuk, jadi tidak bisa dihapus.");
            var barang = db.Satu("SELECT Gambar FROM Barang WHERE ID_Barang=@p0", id);
            Hapus(db, "Barang", "ID_Barang", id);
            GambarBarang.HapusFoto((string)barang["Gambar"]);
        }

        public static void HapusPengguna(Db db, long id)
        {
            Wajib(id != Akun.Id, "Akun yang sedang dipakai tidak bisa dihapus.");
            Kosong(db, "Mutasi WHERE ID_Pengguna", id, "Pengguna ini sudah pernah mencatat. Ubah statusnya menjadi Nonaktif saja.");
            Hapus(db, "Pengguna", "ID_Pengguna", id);
        }

        // Stok dihitung dari mutasi, jadi menghapus mutasi otomatis mengembalikan stok. Trigger menolak bila stoknya jadi minus.
        public static void HapusMutasi(Db db, long id) { Hapus(db, "Mutasi", "ID_Mutasi", id); }

        private static void Kosong(Db db, string dariMana, long id, string pesan)
        {
            Akun.HanyaPemilik();
            Wajib(db.Angka("SELECT COUNT(*) FROM " + dariMana + "=@p0", id) == 0, pesan);
        }

        private static void Hapus(Db db, string tabel, string kolomId, long id)
        {
            Akun.HanyaPemilik();
            Wajib(db.Jalankan("DELETE FROM " + tabel + " WHERE " + kolomId + "=@p0", id) == 1, "Data ini sudah dihapus. Buka ulang layarnya.");
        }

        // ---------- Angka-angka di menu utama ----------
        public static Dictionary<string, object> Ringkasan(Db db)
        {
            var r = db.Satu(@"SELECT (SELECT COUNT(*) FROM Barang) AS barang, (SELECT COUNT(*) FROM Supplier) AS supplier,
                                     (SELECT COUNT(*) FROM Mutasi WHERE Tanggal >= date('now', 'localtime')) AS hariIni,
                                     (SELECT COUNT(*) FROM v_Barang WHERE saranBeli > 0) AS belanja,
                                     SUM(CASE WHEN jenis = 'Normal' THEN terisi ELSE 0 END) AS terisi, SUM(CASE WHEN jenis = 'Normal' THEN kapasitas ELSE 0 END) AS kapasitas,
                                     SUM(CASE WHEN jenis <> 'Normal' THEN terisi ELSE 0 END) AS bad FROM v_Rak");
            r["peringatan"] = Peringatan(db);
            r["nama"] = Akun.Nama; r["peran"] = Akun.Peran; r["pemilik"] = Akun.AdalahPemilik;
            return r;
        }

        private static decimal Desimal(object v) { return Convert.ToDecimal(v ?? 0); }
    }
}
