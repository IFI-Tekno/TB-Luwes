namespace SistemTokoInventori
{
    // Rangka: daftar barang. Peta slot rak dan barang masuk ada di gudang.html.
    public class FormGudang : FormList
    {
        public FormGudang() : base("Gudang", "Data barang dan isi gudang") { }

        protected override string Entri { get { return "entriBarang"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, kode AS Kode, nama AS Nama, harga AS [Harga Jual], stok AS Stok, minStok AS Minimum, satuan AS Satuan,
                                slot AS Slot, supplier AS Supplier
                         FROM v_Barang WHERE nama LIKE @p0 OR kode LIKE @p0 OR barcode LIKE @p0 ORDER BY nama";
            }
        }
        protected override void HapusData(Db db, long id) { Toko.HapusBarang(db, id); }
    }
}
