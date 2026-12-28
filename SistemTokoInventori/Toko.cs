using System;
using System.Collections.Generic;

namespace SistemTokoInventori
{
    // Satu baris keranjang (Kasir) atau satu baris barang masuk
    public class Baris { public long Id; public decimal Qty, Harga; }

    // Semua aturan toko ada di sini. Form dan halaman web hanya memanggilnya.
    public static class Toko
    {
        public const int NilaiPoin = 100;          // 1 poin memotong belanja Rp 100
        public const int BelanjaPerPoin = 10000;   // tiap belanja Rp 10.000 dapat 1 poin

        // Batas wajar, supaya salah ketik (kelebihan nol) langsung ketahuan
        public const long MaksHarga = 1000000000, MaksJumlah = 1000000, MaksUang = 1000000000000;

        private static void Wajib(bool syarat, string pesan) { if (!syarat) throw new SalahIsian(pesan); }
        private static string Sekarang { get { return DateTime.Now.ToString("yyyy-MM-dd HH:mm"); } }

        // ---------- Kasir ----------
        // Total = belanja - diskon - poin x Rp 100 (minimal 0), Kembalian = bayar - total
        public static long Bayar(Db db, long? idPelanggan, decimal diskon, long poin, decimal bayar, List<Baris> isi)
        {
            Wajib(isi.Count > 0, "Keranjang masih kosong.");
            Wajib(diskon >= 0 && poin >= 0, "Diskon dan poin tidak boleh negatif.");
            Wajib(bayar <= MaksUang, "Uang bayar terlalu besar. Periksa lagi jumlah nolnya.");
            long nota = 0;
            db.Transaksi(() =>
            {
                Wajib(idPelanggan == null || db.Angka("SELECT COUNT(*) FROM Pelanggan WHERE ID_Pelanggan=@p0", idPelanggan) == 1, "Pelanggan ini sudah dihapus. Pilih yang lain.");

                // 1. Kurangi stok tiap barang. Harga diambil dari database, bukan dari layar.
                decimal belanja = 0;
                foreach (var b in isi)
                {
                    var barang = AmbilBarang(db, b);
                    if (Berstok(barang))
                        Wajib(b.Qty <= Desimal(barang["stok"]), "Stok " + barang["nama"] + " hanya " + Ui.Angka(barang["stok"]) + " " + barang["satuan"] + ".");
                    b.Harga = Desimal(barang["harga"]);
                    belanja += Kali(b.Qty, b.Harga);
                    UbahStok(db, b.Id, -b.Qty);
                }

                // 2. Hitung total, kembalian, dan poin
                Wajib(diskon <= belanja, "Diskon lebih besar dari belanja (" + Ui.Rp(belanja) + ").");
                long saldo = db.Angka("SELECT Poin FROM Pelanggan WHERE ID_Pelanggan=@p0", idPelanggan);
                long perlu = (long)Math.Ceiling(Math.Max(0, belanja - diskon) / NilaiPoin);
                Wajib(poin <= saldo, "Poin melebihi saldo (" + saldo + " poin).");
                Wajib(poin <= perlu, "Nota ini cukup memakai " + perlu + " poin.");
                decimal total = Math.Max(0, belanja - diskon - poin * NilaiPoin);
                Wajib(bayar >= total, "Uang bayar kurang " + Ui.Rp(total - bayar) + ".");
                long dapat = idPelanggan == null ? 0 : (long)(total / BelanjaPerPoin);

                // 3. Simpan nota, barisnya, dan saldo poin pelanggan
                nota = db.Simpan("Transaksi", "ID_Transaksi", 0, new Dictionary<string, object>
                {
                    { "Tanggal", Sekarang }, { "Total", total }, { "Bayar", bayar }, { "Kembalian", bayar - total },
                    { "Diskon", diskon }, { "PoinDipakai", poin }, { "PoinDidapat", dapat }, { "ID_Pelanggan", idPelanggan },
                });
                foreach (var b in isi)
                    db.Jalankan("INSERT INTO Detail_Transaksi (ID_Transaksi, ID_Item, Qty, HargaSatuan, Subtotal) VALUES (@p0, @p1, @p2, @p3, @p4)",
                                nota, b.Id, b.Qty, b.Harga, Kali(b.Qty, b.Harga));
                UbahPoin(db, idPelanggan, dapat - poin);
            });
            return nota;
        }

        // Kebalikan dari Bayar: stok dan poin dikembalikan
        public static void HapusNota(Db db, long id)
        {
            db.Transaksi(() =>
            {
                var nota = db.Satu("SELECT * FROM v_Nota WHERE id=@p0", id);
                Wajib(nota != null, "Nota " + Ui.Nota(id) + " sudah dihapus.");
                foreach (var d in db.Daftar("SELECT ID_Item, Qty FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id))
                    UbahStok(db, (long)d["ID_Item"], Desimal(d["Qty"]));
                UbahPoin(db, nota["idPelanggan"], Convert.ToInt64(nota["poinDipakai"]) - Convert.ToInt64(nota["poinDidapat"]));
                db.Jalankan("DELETE FROM Detail_Transaksi WHERE ID_Transaksi=@p0", id);
                db.Jalankan("DELETE FROM Transaksi WHERE ID_Transaksi=@p0", id);
            });
        }

        // ---------- Barang masuk ----------
        // Stok bertambah dan harga beli barang mengikuti pembelian terakhir
        public static long BarangMasuk(Db db, long idSupplier, List<Baris> isi)
        {
            Wajib(db.Angka("SELECT COUNT(*) FROM Supplier WHERE ID_Supplier=@p0", idSupplier) == 1, "Pilih supplier dulu.");
            Wajib(isi.Count > 0, "Belum ada barang yang dicatat.");
            long id = 0;
            db.Transaksi(() =>
            {
                id = db.Simpan("Pembelian", "ID_Pembelian", 0, new Dictionary<string, object> { { "Tanggal", Sekarang }, { "ID_Supplier", idSupplier } });
                decimal total = 0;
                foreach (var b in isi)
                {
                    var barang = AmbilBarang(db, b);
                    Wajib(Berstok(barang), barang["nama"] + " tidak memakai stok.");
                    Wajib(b.Harga > 0, "Isi harga beli " + barang["nama"] + ".");
                    Wajib(b.Harga <= MaksHarga, "Harga beli " + barang["nama"] + " terlalu besar. Periksa lagi jumlah nolnya.");
                    db.Jalankan("INSERT INTO Detail_Pembelian (ID_Pembelian, ID_Item, Qty, HargaBeli, Subtotal) VALUES (@p0, @p1, @p2, @p3, @p4)",
                                id, b.Id, b.Qty, b.Harga, Kali(b.Qty, b.Harga));
                    db.Jalankan("UPDATE Item SET HargaBeli=@p0 WHERE ID_Item=@p1", b.Harga, b.Id);
                    UbahStok(db, b.Id, b.Qty);
                    total += Kali(b.Qty, b.Harga);
                }
                db.Jalankan("UPDATE Pembelian SET Total=@p0 WHERE ID_Pembelian=@p1", total, id);
            });
            return id;
        }

        // Kebalikan dari BarangMasuk. Ditolak bila barangnya sudah terlanjur terjual.
        public static void HapusBarangMasuk(Db db, long id)
        {
            db.Transaksi(() =>
            {
                foreach (var d in db.Daftar("SELECT d.ID_Item, d.Qty, i.Nama, i.Stok FROM Detail_Pembelian d JOIN Item i USING (ID_Item) WHERE d.ID_Pembelian=@p0", id))
                {
                    Wajib(Desimal(d["Stok"]) >= Desimal(d["Qty"]), "Stok " + d["Nama"] + " tinggal " + Ui.Angka(d["Stok"]) + ", sebagian sudah terjual. Catatan ini tidak bisa dihapus.");
                    UbahStok(db, (long)d["ID_Item"], -Desimal(d["Qty"]));
                }
                db.Jalankan("DELETE FROM Detail_Pembelian WHERE ID_Pembelian=@p0", id);
                Hapus(db, "Pembelian", "ID_Pembelian", id);
            });
        }

        // ---------- Hapus data induk: ditolak bila masih dipakai tabel lain ----------
        public static void HapusPelanggan(Db db, long id)
        {
            Wajib(db.Angka("SELECT COUNT(*) FROM Transaksi WHERE ID_Pelanggan=@p0", id) == 0, "Pelanggan ini sudah punya nota, jadi tidak bisa dihapus.");
            Hapus(db, "Pelanggan", "ID_Pelanggan", id);
        }

        public static void HapusSupplier(Db db, long id)
        {
            Wajib(db.Angka("SELECT COUNT(*) FROM Item WHERE ID_Supplier=@p0", id) == 0, "Supplier ini masih memasok barang, jadi tidak bisa dihapus.");
            Wajib(db.Angka("SELECT COUNT(*) FROM Pembelian WHERE ID_Supplier=@p0", id) == 0, "Supplier ini punya catatan barang masuk, jadi tidak bisa dihapus.");
            Hapus(db, "Supplier", "ID_Supplier", id);
        }

        public static void HapusBarang(Db db, long id)
        {
            Wajib(db.Angka("SELECT COUNT(*) FROM Detail_Transaksi WHERE ID_Item=@p0", id) == 0, "Barang ini sudah pernah terjual, jadi tidak bisa dihapus.");
            Wajib(db.Angka("SELECT COUNT(*) FROM Detail_Pembelian WHERE ID_Item=@p0", id) == 0, "Barang ini punya catatan barang masuk, jadi tidak bisa dihapus.");
            var barang = db.Satu("SELECT Gambar FROM Item WHERE ID_Item=@p0", id);
            Hapus(db, "Item", "ID_Item", id);
            GambarBarang.HapusFoto((string)barang["Gambar"]);
        }

        // ---------- Gudang & menu ----------
        public static long Kapasitas(Db db) { return db.Angka("SELECT Nilai FROM Pengaturan WHERE Kunci='KapasitasSlot'"); }

        public static void SimpanKapasitas(Db db, long slot)
        {
            Wajib(slot >= 1, "Kapasitas minimal 1 slot.");
            Wajib(slot <= 10000, "Kapasitas paling banyak 10.000 slot.");
            db.Jalankan("UPDATE Pengaturan SET Nilai=@p0 WHERE Kunci='KapasitasSlot'", slot.ToString());
        }

        // Angka-angka di menu utama
        public static Dictionary<string, object> Ringkasan(Db db)
        {
            return db.Satu(@"SELECT (SELECT COUNT(*) FROM Transaksi) AS nota, (SELECT MAX(Tanggal) FROM Transaksi) AS notaTerakhir,
                                    (SELECT COUNT(*) FROM Pelanggan) AS pelanggan, (SELECT COUNT(*) FROM Supplier) AS supplier,
                                    COUNT(*) AS barang, SUM(restok) AS restok, SUM(slot) AS slot, @p0 AS kapasitas FROM v_Barang", Kapasitas(db));
        }

        // ---------- Pembantu ----------
        // Qty bisa pecahan (0,33 m3), uangnya dibulatkan ke rupiah
        private static decimal Kali(decimal qty, decimal harga) { return Math.Round(qty * harga, MidpointRounding.AwayFromZero); }

        private static void Hapus(Db db, string tabel, string kolomId, long id)
        {
            Wajib(db.Jalankan("DELETE FROM " + tabel + " WHERE " + kolomId + "=@p0", id) == 1, "Data ini sudah dihapus. Buka ulang layarnya.");
        }

        private static Dictionary<string, object> AmbilBarang(Db db, Baris b)
        {
            var barang = db.Satu("SELECT * FROM v_Barang WHERE id=@p0", b.Id);
            Wajib(barang != null, "Ada barang yang sudah dihapus. Muat ulang layar ini.");
            Wajib(b.Qty > 0, "Jumlah " + barang["nama"] + " harus lebih dari 0.");
            Wajib(b.Qty == Math.Round(b.Qty, 2), "Jumlah " + barang["nama"] + " paling banyak 2 angka di belakang koma.");
            Wajib(b.Qty <= MaksJumlah, "Jumlah " + barang["nama"] + " terlalu besar. Periksa lagi jumlah nolnya.");
            return barang;
        }

        private static bool Berstok(Dictionary<string, object> barang) { return (long)barang["berstok"] == 1; }

        // Jasa dan NonInventori tidak punya stok, jadi dilewati
        private static void UbahStok(Db db, long idItem, decimal selisih)
        {
            db.Jalankan("UPDATE Item SET Stok = round(COALESCE(Stok, 0) + @p0, 2) WHERE ID_Item=@p1 AND COALESCE(Tipe, 'Fisik') NOT IN ('Jasa', 'NonInventori')", selisih, idItem);
        }

        private static void UbahPoin(Db db, object idPelanggan, long selisih)
        {
            db.Jalankan("UPDATE Pelanggan SET Poin = MAX(0, COALESCE(Poin, 0) + @p0) WHERE ID_Pelanggan=@p1", selisih, idPelanggan);
        }

        private static decimal Desimal(object v) { return Convert.ToDecimal(v ?? 0); }
    }
}
