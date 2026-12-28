namespace SistemTokoInventori
{
    // Form List tabel Mutasi. Ditimpa mutasi.html.
    public class FormMutasi : FormList
    {
        public FormMutasi() : base("Keluar Masuk", "Semua catatan barang masuk, keluar, dan bad stock", "mutasi", "mutasi.html") { }

        protected override string Entri { get { return "entriMutasi"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, tanggal AS Tanggal, jenis AS Jenis, barang AS Barang, jumlah AS Jumlah, satuan AS Satuan, alasan AS Alasan,
                                pengguna AS Pencatat, catatan AS Catatan
                         FROM v_Mutasi WHERE barang LIKE @p0 OR jenis LIKE @p0 OR alasan LIKE @p0 OR tanggal LIKE @p0 ORDER BY tanggal DESC, id DESC";
            }
        }
        protected override void HapusData(Db db, long id) { Gudang.HapusMutasi(db, id); }
    }
}
