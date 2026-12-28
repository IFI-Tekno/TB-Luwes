using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SistemTokoInventori
{
    // Dipanggil form: TampilanWeb.Pasang(this, "kasir.html").
    // Dipisah dari LapisanWeb supaya form tetap bisa dibuka walau DLL WebView2 tidak ada.
    public static class TampilanWeb
    {
        public static void Pasang(Form f, string halaman)
        {
            f.Shown += (s, e) =>
            {
                try { Mulai(f, halaman); }
                catch (Exception) { TidakTersedia(f); }
            };
        }

        // Method sendiri, supaya galat "DLL tidak ditemukan" muncul di dalam try di atas
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Mulai(Form f, string halaman) { new LapisanWeb(f).Mulai(halaman); }

        public static void TidakTersedia(Form f) { f.Text += "  (WebView2 tidak tersedia, memakai tampilan WinForms)"; }
    }

    // Halaman web (WebView2) yang menimpa sebuah form. Form di bawahnya tetap ada sebagai rangka dan cadangan.
    public class LapisanWeb
    {
        private const string HostWeb = "web.tbluwes", HostFoto = "foto.tbluwes";   // alamat palsu yang menunjuk ke folder aplikasi
        private static CoreWebView2Environment mesin;                               // satu mesin browser untuk semua layar

        private readonly Form form;
        private readonly JembatanWeb jembatan;
        private readonly WebView2 web = new WebView2();

        public LapisanWeb(Form f)
        {
            form = f;
            jembatan = new JembatanWeb("https://" + HostFoto + "/", BukaLayar);
            form.FormClosing += (s, e) =>
            {
                if (jembatan.BelumDisimpan && e.CloseReason != CloseReason.WindowsShutDown && !Ui.Yakin("Masih ada yang belum disimpan dan akan hilang. Tetap tutup?")) e.Cancel = true;
            };
        }

        public async void Mulai(string halaman)
        {
            try
            {
                // 1. Pasang WebView2 menutupi seluruh form, disembunyikan sampai halamannya siap
                web.Visible = false;
                web.Bounds = form.ClientRectangle;
                web.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                web.DefaultBackgroundColor = Ui.Latar;
                form.Controls.Add(web);
                form.FormClosed += (s, e) => web.Dispose();

                // 2. Nyalakan mesin browser
                if (mesin == null)
                {
                    string prosesor = Environment.Is64BitProcess ? "win-x64" : "win-x86";
                    CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(ConnectionManager.Folder, "runtimes", prosesor, "native"));
                    mesin = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Path.GetTempPath(), "TBLuwes"));
                }
                await web.EnsureCoreWebView2Async(mesin);

                // 3. Hubungkan folder dan pesan dari halaman web, lalu buka halamannya
                var inti = web.CoreWebView2;
                Directory.CreateDirectory(GambarBarang.FolderFoto);
                inti.SetVirtualHostNameToFolderMapping(HostWeb, Path.Combine(ConnectionManager.Folder, "Web"), CoreWebView2HostResourceAccessKind.Allow);
                inti.SetVirtualHostNameToFolderMapping(HostFoto, GambarBarang.FolderFoto, CoreWebView2HostResourceAccessKind.Allow);
                inti.Settings.AreBrowserAcceleratorKeysEnabled = false;   // F5 tidak memuat ulang halaman
                inti.Settings.AreDefaultContextMenusEnabled = false;
                inti.WebMessageReceived += (s, e) =>
                {
                    string pesan = e.WebMessageAsJson;
                    form.BeginInvoke((Action)(() => Jawab(pesan)));       // ditunda supaya boleh membuka jendela lain
                };
                inti.NavigationCompleted += (s, e) => { web.Visible = true; web.BringToFront(); web.Focus(); };
                inti.Navigate("https://" + HostWeb + "/" + halaman);
            }
            catch (Exception)
            {
                if (!form.IsDisposed) TampilanWeb.TidakTersedia(form);
            }
        }

        private void Jawab(string pesan)
        {
            string jawaban = jembatan.Tangani(pesan);
            if (!web.IsDisposed) web.CoreWebView2.PostWebMessageAsJson(jawaban);
        }

        // Halaman web minta sebuah jendela dibuka; jawabannya dikirim setelah jendela itu ditutup
        private object BukaLayar(string nama, int id)
        {
            if (nama == "tutup") { form.BeginInvoke((Action)form.Close); return null; }
            if (nama == "gantiAkun") { ((FormMenu)form).GantiAkun(); return ""; }
            if (nama == "periksa") { MessageBox.Show(form, Aturan.Laporan(), "Periksa data"); return ""; }
            if (nama == "cadangkan") return Cadangan.PilihLaluSimpan(form);
            if (nama == "pulihkan") {
                string hasil = Cadangan.PilihLaluPulihkan(form);
                if (Akun.Id == 0) ((FormMenu)form).GantiAkun();   // daftar penggunanya berganti, jadi harus masuk lagi
                return hasil;
            }
            using (var f = Layar.Buat(nama, id))
            {
                bool disimpan = f.ShowDialog(form) == DialogResult.OK;
                return new { disimpan, id = disimpan ? ((FormEntri)f).Id : 0 };
            }
        }
    }
}
