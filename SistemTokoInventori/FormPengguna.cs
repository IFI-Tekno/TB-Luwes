namespace SistemTokoInventori
{
    // Form List tabel Pengguna. Ditimpa pengguna.html.
    public class FormPengguna : FormList
    {
        public FormPengguna() : base("Pengguna", "Akun yang boleh masuk ke aplikasi", "pengguna", "pengguna.html") { }

        protected override string Entri { get { return "entriPengguna"; } }
        protected override string Query
        {
            get
            {
                return @"SELECT ID_Pengguna AS ID, Username AS [ID masuk], Nama, Peran, Status FROM Pengguna
                         WHERE Username LIKE @p0 OR Nama LIKE @p0 ORDER BY Nama";
            }
        }
        protected override void HapusData(Db db, long id) { Gudang.HapusPengguna(db, id); }
    }
}
