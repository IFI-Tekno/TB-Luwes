using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;

namespace SistemTokoInventori
{
    // Satu koneksi database beserta cara memakainya. Contoh:
    //   using (var db = new Db())
    //       db.Jalankan("UPDATE Item SET Stok=@p0 WHERE ID_Item=@p1", 10, 5);
    // Nilai selalu dikirim sebagai parameter (@p0, @p1, ...) supaya aman dari SQL injection.
    public class Db : IDisposable
    {
        private readonly SQLiteConnection conn = ConnectionManager.Get();

        public void Dispose() { conn.Dispose(); }

        private SQLiteCommand Perintah(string sql, object[] nilai)
        {
            var cmd = new SQLiteCommand(sql, conn);
            for (int i = 0; i < nilai.Length; i++)
            {
                object v = nilai[i] ?? DBNull.Value;
                cmd.Parameters.AddWithValue("@p" + i, v is decimal ? Convert.ToDouble(v) : v);   // SQLite menyimpan angka pecahan sebagai double
            }
            return cmd;
        }

        // INSERT / UPDATE / DELETE. Mengembalikan jumlah baris yang berubah.
        public int Jalankan(string sql, params object[] nilai)
        {
            using (var cmd = Perintah(sql, nilai)) return cmd.ExecuteNonQuery();
        }

        // Satu angka, misalnya COUNT(*) atau SUM(...); 0 bila kosong
        public long Angka(string sql, params object[] nilai)
        {
            using (var cmd = Perintah(sql, nilai))
            {
                object v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? 0 : Convert.ToInt64(v);
            }
        }

        // Hasil SELECT untuk DataGridView dan ComboBox
        public DataTable Tabel(string sql, params object[] nilai)
        {
            var dt = new DataTable();
            using (var da = new SQLiteDataAdapter(Perintah(sql, nilai))) da.Fill(dt);
            return dt;
        }

        // Hasil SELECT sebagai daftar baris; tiap baris berisi pasangan nama kolom dan nilainya
        public List<Dictionary<string, object>> Daftar(string sql, params object[] nilai)
        {
            var hasil = new List<Dictionary<string, object>>();
            using (var cmd = Perintah(sql, nilai))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    hasil.Add(Enumerable.Range(0, r.FieldCount).ToDictionary(r.GetName, i => r.IsDBNull(i) ? null : r.GetValue(i)));
            return hasil;
        }

        // Baris pertama saja; null bila tidak ada
        public Dictionary<string, object> Satu(string sql, params object[] nilai)
        {
            return Daftar(sql, nilai).FirstOrDefault();
        }

        // id = 0 berarti data baru (INSERT), selain itu UPDATE. Mengembalikan id barisnya.
        public long Simpan(string tabel, string kolomId, long id, Dictionary<string, object> isi)
        {
            var kolom = isi.Keys.ToList();
            string sql = id == 0
                ? "INSERT INTO " + tabel + " (" + string.Join(", ", kolom) + ") VALUES (" + string.Join(", ", kolom.Select((k, i) => "@p" + i)) + ")"
                : "UPDATE " + tabel + " SET " + string.Join(", ", kolom.Select((k, i) => k + "=@p" + i)) + " WHERE " + kolomId + "=" + id;
            Jalankan(sql, isi.Values.ToArray());
            return id == 0 ? conn.LastInsertRowId : id;
        }

        // Beberapa perintah sekaligus: semua berhasil, atau semua dibatalkan
        public void Transaksi(Action kerja)
        {
            using (var tx = conn.BeginTransaction())   // tanpa Commit, using otomatis membatalkan
            {
                kerja();
                tx.Commit();
            }
        }
    }
}
