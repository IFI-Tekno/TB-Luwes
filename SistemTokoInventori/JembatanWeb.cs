using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace SistemTokoInventori
{
    // Penghubung halaman web (JavaScript) dengan C#.
    //   Web mengirim  : { id, aksi, data }
    //   C# menjawab   : { id, ok: true, data }  atau  { id, ok: false, pesan }
    public class JembatanWeb
    {
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly string alamatFoto;
        private readonly Func<string, int, object> bukaLayar;   // membuka jendela WinForms (diisi LapisanWeb)

        private bool sedangBuka;

        // Diisi halaman web: true bila ada keranjang atau catatan yang belum disimpan (lihat LapisanWeb)
        public bool BelumDisimpan { get; private set; }

        public JembatanWeb(string alamatFoto, Func<string, int, object> bukaLayar)
        {
            this.alamatFoto = alamatFoto;
            this.bukaLayar = bukaLayar;
        }

        public string Tangani(string pesan)
        {
            object id = null;
            try
            {
                var p = json.Deserialize<Dictionary<string, object>>(pesan);
                id = p["id"];
                var data = p.ContainsKey("data") ? (Dictionary<string, object>)p["data"] : new Dictionary<string, object>();
                return json.Serialize(new { id, ok = true, data = Proses((string)p["aksi"], data) });
            }
            catch (Exception ex)
            {
                return json.Serialize(new { id, ok = false, pesan = Galat.Pesan(ex) });
            }
        }

        private object Proses(string aksi, Dictionary<string, object> d)
        {
            if (aksi == "buka")
            {
                if (sedangBuka) return null;   // klik ganda tidak membuka dua jendela
                sedangBuka = true;
                try { return bukaLayar((string)d["nama"], (int)Angka(d, "id")); }
                finally { sedangBuka = false; }
            }
            if (aksi == "belumDisimpan") { BelumDisimpan = (bool)d["ada"]; return true; }

            if (Akun.Id == 0) throw new SalahIsian("Masuk dulu.");
            using (var db = new Db())
                switch (aksi)
                {
                    // Membaca data
                    case "menu": return Gudang.Ringkasan(db);
                    case "akun": return new { nama = Akun.Nama, peran = Akun.Peran, pemilik = Akun.AdalahPemilik };
                    case "gudang": return new { barang = Barang(db), rak = db.Daftar("SELECT * FROM v_Rak ORDER BY jenis DESC, id"), waspada = Gudang.Waspada, pemilik = Akun.AdalahPemilik };
                    case "gerakan": return db.Daftar("SELECT idBarang AS b, tanggal AS t, baik, cacat FROM v_Mutasi ORDER BY tanggal, id");   // untuk mesin waktu
                    case "mutasi": return Mutasi(db, Angka(d, "idBarang"), Angka(d, "idSupplier"), Teks(d, "jenis"), Teks(d, "cari"));
                    case "supplier": return Supplier(db);
                    case "pengguna": Akun.HanyaPemilik(); return db.Daftar("SELECT ID_Pengguna AS id, Username AS username, Nama AS nama, Peran AS peran, Status AS status, (SELECT COUNT(*) FROM Mutasi m WHERE m.ID_Pengguna = p.ID_Pengguna) AS catatan FROM Pengguna p ORDER BY Nama");
                    case "alasan": return Gudang.Alasan;

                    // Mengubah data: aturannya ada di Gudang.cs
                    case "catat": Gudang.Catat(db, Isi(d)); return Gudang.Peringatan(db);
                    case "hapusMutasi": Gudang.HapusMutasi(db, (long)Angka(d, "id")); return true;
                    case "hapusBarang": Gudang.HapusBarang(db, (long)Angka(d, "id")); return true;
                    case "hapusRak": Gudang.HapusRak(db, (long)Angka(d, "id")); return true;
                    case "hapusSupplier": Gudang.HapusSupplier(db, (long)Angka(d, "id")); return true;
                    case "hapusPengguna": Gudang.HapusPengguna(db, (long)Angka(d, "id")); return true;
                    default: throw new SalahIsian("Aksi tidak dikenal: " + aksi);
                }
        }

        // ---------- Membaca data ----------
        private List<Dictionary<string, object>> Barang(Db db)
        {
            var daftar = db.Daftar("SELECT * FROM v_Barang ORDER BY nama");
            foreach (var b in daftar)
            {
                string kategori = GambarBarang.Kategori((string)b["nama"]), foto = (string)b["foto"];
                bool adaFoto = GambarBarang.NamaSah(foto) && File.Exists(Path.Combine(GambarBarang.FolderFoto, foto));
                b["kategori"] = kategori;
                b["gambar"] = adaFoto ? alamatFoto + foto : "ilustrasi/" + kategori + ".png";
            }
            return daftar;
        }

        // persenCacat = barang cacat dibagi semua barang yang pernah dikirim supplier itu
        private static object Supplier(Db db)
        {
            return db.Daftar(@"SELECT s.ID_Supplier AS id, s.Nama AS nama, s.Kontak AS telepon, s.Alamat AS alamat,
                                      COALESCE(SUM(CASE WHEN m.alasan = 'Cacat dari supplier' THEN m.jumlah END) * 100.0 /
                                               SUM(CASE WHEN m.alasan = 'Pembelian' OR m.jenis = 'Masuk cacat' THEN m.jumlah END), 0) AS persenCacat
                               FROM Supplier s LEFT JOIN v_Mutasi m ON m.idSupplier = s.ID_Supplier GROUP BY s.ID_Supplier ORDER BY s.Nama");
        }

        // 200 catatan terbaru. 0 atau "" berarti semua.
        private static object Mutasi(Db db, decimal idBarang, decimal idSupplier, string jenis, string cari)
        {
            return db.Daftar(@"SELECT id, tanggal, jenis, jumlah, alasan, catatan, idBarang, barang, satuan, pengguna FROM v_Mutasi
                               WHERE (@p0 = 0 OR idBarang = @p0) AND (@p1 = 0 OR idSupplier = @p1) AND (@p2 = '' OR jenis = @p2 OR (@p2 = 'Bad stock' AND cacat <> 0))
                                 AND (barang LIKE @p3 OR alasan LIKE @p3 OR tanggal LIKE @p3 OR pengguna LIKE @p3 OR catatan LIKE @p3)
                               ORDER BY tanggal DESC, id DESC LIMIT 200", idBarang, idSupplier, jenis, "%" + cari + "%");
        }

        // ---------- Membaca isian dari web ----------
        private static decimal Angka(Dictionary<string, object> d, string k)
        {
            return d.ContainsKey(k) ? Convert.ToDecimal(d[k], CultureInfo.InvariantCulture) : 0;
        }

        // Teks dipotong 200 huruf
        private static string Teks(Dictionary<string, object> d, string k)
        {
            string s = d.ContainsKey(k) ? ((string)d[k]).Trim() : "";
            return s.Length > 200 ? s.Substring(0, 200) : s;
        }

        // Catatan keluar masuk: [{ jenis, idBarang, jumlah, alasan, catatan }, ...]
        private static List<Catatan> Isi(Dictionary<string, object> d)
        {
            return ((System.Collections.ArrayList)d["isi"]).Cast<Dictionary<string, object>>()
                .Select(c => new Catatan { Jenis = Teks(c, "jenis"), IdBarang = (long)Angka(c, "idBarang"), Jumlah = Angka(c, "jumlah"), Alasan = Teks(c, "alasan"), Keterangan = Teks(c, "catatan") }).ToList();
        }
    }
}
