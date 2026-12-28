namespace SistemTokoInventori
{
    // Form List tabel Rak. Ditimpa rak.html.
    public class FormRak : FormList
    {
        public FormRak() : base("Data Rak", "Tempat menyimpan barang dan kapasitasnya", "rak", "rak.html") { }

        protected override string Entri { get { return "entriRak"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, kode AS Kode, nama AS Nama, jenis AS Jenis, kapasitas AS Kapasitas, terisi AS Terisi, barang AS [Jumlah barang]
                         FROM v_Rak WHERE kode LIKE @p0 OR nama LIKE @p0 ORDER BY id";
            }
        }
        protected override void HapusData(Db db, long id) { Gudang.HapusRak(db, id); }
    }
}
