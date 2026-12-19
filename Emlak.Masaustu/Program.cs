using System.IO;
using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Emlak.Core.Servisler;
using Emlak.Masaustu.Formlar;
using Emlak.Veri;

namespace Emlak.Masaustu;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Fiyat ve tarihler Türkçe biçimde gösterilsin (9.500.000).
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkceGrid();
        Application.ThreadException += (_, e) => BeklenmeyenHata(e.Exception);

        try
        {
            // Web sitesiyle aynı veritabanı (bkz. VeriYolu). Eski sürümden kalan veri varsa bir kez kopyalanır.
            VeriYolu.Hazirla(eskiKlasor: WebKlasoru());
            var depo = new SqliteDepo(VeriYolu.Veritabani);
            var uygulama = new UygulamaServisleri(
                OrnekVeri.Olustur(depo), new KullaniciServisi(depo), depo);

            using var giris = new GirisFormu(uygulama.Kullanicilar);
            if (giris.ShowDialog() != DialogResult.OK || giris.Kullanici is null) return;

            Application.Run(new AnaForm(giris.Kullanici, uygulama));
        }
        catch (Exception e)
        {
            BeklenmeyenHata(e);
        }
    }

    // Visual Studio'dan çalışırken Emlak.Web klasörü: bin\Debug\net9.0-windows'tan dört üst klasör.
    private static string WebKlasoru() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Emlak.Web"));

    private static void BeklenmeyenHata(Exception e) =>
        XtraMessageBox.Show($"Beklenmeyen bir hata oluştu:\n\n{e.Message}", "Anahtar Emlak",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
}
