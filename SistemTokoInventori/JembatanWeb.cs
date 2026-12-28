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
            if (aksi == "buka") return bukaLayar((string)d["nama"], (int)Angka(d, "id"));
            if (aksi == "belumDisimpan") { BelumDisimpan = (bool)d["ada"]; return true; }

            using (var db = new Db())
                switch (aksi)
                {
                    // Membaca data
                    case "menu": return Toko.Ringkasan(db);
                    case "barang": return new { barang = Barang(db), kapasitas = Toko.Kapasitas(db) };
                    case "pelanggan": return new { nilaiPoin = Toko.NilaiPoin, daftar = Pelanggan(db) };
                    case "supplier": return new { daftar = Supplier(db), barang = Barang(db) };
                    case "nota": return Nota(db, Angka(d, "id"), Angka(d, "idPelanggan"), Teks(d, "cari"));
                    case "barangMasuk": return BarangMasuk(db, Angka(d, "idSupplier"));

                    // Mengubah data: aturannya ada di Toko.cs
                    case "bayar":
                        long id = Toko.Bayar(db, d["idPelanggan"] == null ? (long?)null : (long)Angka(d, "idPelanggan"),
                                             Angka(d, "diskon"), (long)Angka(d, "poin"), Angka(d, "bayar"), Isi(d));
                        return Nota(db, id, 0, "")[0];
                    case "simpanBarangMasuk": return Toko.BarangMasuk(db, (long)Angka(d, "idSupplier"), Isi(d));
                    case "simpanKapasitas": Toko.SimpanKapasitas(db, (long)Angka(d, "kapasitas")); return true;
                    case "hapusNota": Toko.HapusNota(db, (long)Angka(d, "id")); return true;
                    case "hapusBarangMasuk": Toko.HapusBarangMasuk(db, (long)Angka(d, "id")); return true;
                    case "hapusBarang": Toko.HapusBarang(db, (long)Angka(d, "id")); return true;
                    case "hapusPelanggan": Toko.HapusPelanggan(db, (long)Angka(d, "id")); return true;
                    case "hapusSupplier": Toko.HapusSupplier(db, (long)Angka(d, "id")); return true;
                    default: throw new SalahIsian("Aksi tidak dikenal: " + aksi);
                }
        }

        // ---------- Membaca data ----------
        private List<Dictionary<string, object>> Barang(Db db)
        {
            var daftar = db.Daftar("SELECT * FROM v_Barang ORDER BY nama");
            foreach (var b in daftar)
            {
                string kategori = GambarBarang.Kategori((string)b["nama"], (string)b["tipe"]), foto = (string)b["foto"];
                bool adaFoto = GambarBarang.NamaSah(foto) && File.Exists(Path.Combine(GambarBarang.FolderFoto, foto));
                b["kategori"] = kategori;
                b["gambar"] = adaFoto ? alamatFoto + foto : "ilustrasi/" + kategori + ".png";
            }
            return daftar;
        }

        private static object Pelanggan(Db db)
        {
            return db.Daftar(@"SELECT p.ID_Pelanggan AS id, p.Nama AS nama, p.Telepon AS telepon, p.Alamat AS alamat, p.Poin AS poin,
                                      COUNT(t.ID_Transaksi) AS nota, COALESCE(SUM(t.Total), 0) AS belanja
                               FROM Pelanggan p LEFT JOIN Transaksi t USING (ID_Pelanggan) GROUP BY p.ID_Pelanggan ORDER BY p.Nama");
        }

        private static object Supplier(Db db)
        {
            return db.Daftar("SELECT ID_Supplier AS id, Nama_Supplier AS nama, Kontak AS telepon, Alamat AS alamat FROM Supplier ORDER BY Nama_Supplier");
        }

        // 100 nota terbaru beserta barangnya. id / idPelanggan = 0 berarti semua.
        private static List<Dictionary<string, object>> Nota(Db db, decimal id, decimal idPelanggan, string cari)
        {
            var daftar = db.Daftar(@"SELECT * FROM v_Nota
                                     WHERE (@p0 = 0 OR id = @p0) AND (@p1 = 0 OR idPelanggan = @p1)
                                       AND (pelanggan LIKE @p2 OR tanggal LIKE @p2 OR printf('#%04d', id) LIKE @p2)
                                     ORDER BY id DESC LIMIT 100", id, idPelanggan, "%" + cari + "%");
            foreach (var n in daftar)
                n["baris"] = db.Daftar(@"SELECT i.Nama AS nama, i.Satuan AS satuan, d.Qty AS qty, d.HargaSatuan AS harga, d.Subtotal AS subtotal
                                         FROM Detail_Transaksi d JOIN Item i USING (ID_Item) WHERE d.ID_Transaksi=@p0 ORDER BY d.ID_Detail", n["id"]);
            return daftar;
        }

        // 100 catatan barang masuk terbaru beserta barangnya
        private static object BarangMasuk(Db db, decimal idSupplier)
        {
            var daftar = db.Daftar(@"SELECT p.ID_Pembelian AS id, p.Tanggal AS tanggal, p.Total AS total, s.Nama_Supplier AS supplier
                                     FROM Pembelian p JOIN Supplier s USING (ID_Supplier) WHERE @p0 = 0 OR ID_Supplier = @p0
                                     ORDER BY p.ID_Pembelian DESC LIMIT 100", idSupplier);
            foreach (var m in daftar)
                m["baris"] = db.Daftar(@"SELECT i.Nama AS nama, i.Satuan AS satuan, d.Qty AS qty, d.HargaBeli AS harga, d.Subtotal AS subtotal
                                         FROM Detail_Pembelian d JOIN Item i USING (ID_Item) WHERE d.ID_Pembelian=@p0 ORDER BY d.ID_Detail", m["id"]);
            return daftar;
        }

        // ---------- Membaca isian dari web ----------
        private static decimal Angka(Dictionary<string, object> d, string k)
        {
            return d.ContainsKey(k) ? Convert.ToDecimal(d[k], CultureInfo.InvariantCulture) : 0;
        }

        // Kata pencarian, dipotong 100 huruf
        private static string Teks(Dictionary<string, object> d, string k)
        {
            string s = d.ContainsKey(k) ? ((string)d[k]).Trim() : "";
            return s.Length > 100 ? s.Substring(0, 100) : s;
        }

        // Baris keranjang: [{ id, qty, harga }, ...]
        private static List<Baris> Isi(Dictionary<string, object> d)
        {
            return ((System.Collections.ArrayList)d["isi"]).Cast<Dictionary<string, object>>()
                .Select(b => new Baris { Id = (long)Angka(b, "id"), Qty = Angka(b, "qty"), Harga = Angka(b, "harga") }).ToList();
        }
    }
}
