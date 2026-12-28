namespace SistemTokoInventori
{
    // Form List tabel Barang. Ditimpa barang.html.
    public class FormBarang : FormList
    {
        public FormBarang() : base("Data Barang", "Barang, letak rak, dan stoknya", "gudang", "barang.html") { }

        protected override string Entri { get { return "entriBarang"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, kode AS Kode, nama AS Nama, rak AS Rak, stok AS Stok, cacat AS [Bad stock], satuan AS Satuan, minStok AS Minimum,
                                slot AS Slot, supplier AS Supplier
                         FROM v_Barang WHERE nama LIKE @p0 OR kode LIKE @p0 OR rak LIKE @p0 ORDER BY nama";
            }
        }
        protected override void HapusData(Db db, long id) { Gudang.HapusBarang(db, id); }
    }
}
