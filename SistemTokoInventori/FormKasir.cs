namespace SistemTokoInventori
{
    // Rangka: daftar nota. Transaksi dilakukan di kasir.html.
    public class FormKasir : FormList
    {
        public FormKasir() : base("Kasir", "Daftar nota penjualan") { }

        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, tanggal AS Tanggal, pelanggan AS Pelanggan, total AS Total, bayar AS Bayar, kembalian AS Kembalian
                         FROM v_Nota WHERE pelanggan LIKE @p0 OR tanggal LIKE @p0 ORDER BY id DESC";
            }
        }
        protected override void HapusData(Db db, long id) { Toko.HapusNota(db, id); }
    }
}
