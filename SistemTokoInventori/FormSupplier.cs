namespace SistemTokoInventori
{
    // Form List tabel Supplier. Ditimpa supplier.html.
    public class FormSupplier : FormList
    {
        public FormSupplier() : base("Supplier", "Pemasok barang", "supplier", "supplier.html") { }

        protected override string Entri { get { return "entriSupplier"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT ID_Supplier AS ID, Nama, Kontak, Alamat FROM Supplier
                         WHERE Nama LIKE @p0 OR Kontak LIKE @p0 OR Alamat LIKE @p0 ORDER BY Nama";
            }
        }
        protected override void HapusData(Db db, long id) { Gudang.HapusSupplier(db, id); }
    }
}
