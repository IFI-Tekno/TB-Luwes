namespace SistemTokoInventori
{
    // Rangka: daftar supplier. Ditimpa supplier.html.
    public class FormSupplier : FormList
    {
        public FormSupplier() : base("Supplier", "Pemasok barang") { }

        protected override string Entri { get { return "entriSupplier"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT ID_Supplier AS ID, Nama_Supplier AS Nama, Kontak, Alamat FROM Supplier
                         WHERE Nama_Supplier LIKE @p0 OR Kontak LIKE @p0 OR Alamat LIKE @p0 ORDER BY Nama_Supplier";
            }
        }
        protected override void HapusData(Db db, long id) { Toko.HapusSupplier(db, id); }
    }
}
