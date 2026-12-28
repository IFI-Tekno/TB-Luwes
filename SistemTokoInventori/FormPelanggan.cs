namespace SistemTokoInventori
{
    // Rangka: daftar pelanggan. Ditimpa pelanggan.html.
    public class FormPelanggan : FormList
    {
        public FormPelanggan() : base("Pelanggan", "Data pelanggan dan poin") { }

        protected override string Entri { get { return "entriPelanggan"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT ID_Pelanggan AS ID, Nama, Telepon, Alamat, Poin FROM Pelanggan
                         WHERE Nama LIKE @p0 OR Telepon LIKE @p0 OR Alamat LIKE @p0 ORDER BY Nama";
            }
        }
        protected override void HapusData(Db db, long id) { Toko.HapusPelanggan(db, id); }
    }
}
