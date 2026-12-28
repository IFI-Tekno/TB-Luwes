namespace SistemTokoInventori
{
    // Rangka: isi tiap rak. Peta WizTree dan mesin waktu ada di gudang.html.
    public class FormGudang : FormList
    {
        public FormGudang() : base("Gudang", "Isi tiap rak", "gudang", "gudang.html") { }

        protected override void TombolLain(int x)
        {
            Ui.Tombol(this, "Data barang", x, 76, (s, e) => BukaLayar("Barang"), true);
            Ui.Tombol(this, "Data rak", x + 108, 76, (s, e) => BukaLayar("Rak"));
        }

        protected override string Query
        {
            get
            {
                return @"SELECT id AS ID, kode AS Kode, nama AS Nama, jenis AS Jenis, terisi AS [Slot terisi], kapasitas AS Kapasitas,
                                terisi * 100 / kapasitas AS Persen FROM v_Rak WHERE kode LIKE @p0 OR nama LIKE @p0 ORDER BY id";
            }
        }
    }
}
