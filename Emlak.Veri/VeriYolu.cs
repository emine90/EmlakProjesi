namespace Emlak.Veri;

// Veritabanı ve fotoğraflar proje klasöründe değil, kullanıcının uygulama veri klasöründe durur
// (Windows'ta %LOCALAPPDATA%\AnahtarEmlak). Böylece web ve masaüstü aynı dosyaları kullanır
// ve kişisel veriler yanlışlıkla GitHub'a yüklenmez.
public static class VeriYolu
{
    public static string Klasor { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AnahtarEmlak");

    public static string Veritabani => Path.Combine(Klasor, "emlak.db");
    public static string Fotograflar => Path.Combine(Klasor, "fotograflar");

    /// <summary>Klasörleri oluşturur. Eski sürümün Emlak.Web içindeki verisi varsa bir kez buraya kopyalar.</summary>
    public static void Hazirla(string? eskiKlasor)
    {
        Directory.CreateDirectory(Fotograflar);
        if (eskiKlasor is null || File.Exists(Veritabani)) return;

        var eskiDb = Path.Combine(eskiKlasor, "emlak.db");
        if (!File.Exists(eskiDb)) return;
        var eskiFotolar = Path.Combine(eskiKlasor, "fotograflar");
        if (Directory.Exists(eskiFotolar))
            foreach (var dosya in Directory.GetFiles(eskiFotolar))
                File.Copy(dosya, Path.Combine(Fotograflar, Path.GetFileName(dosya)), overwrite: false);
        File.Copy(eskiDb, Veritabani);   // en son kopyalanır: yarıda kalırsa bir dahaki açılışta yeniden denenir
    }
}
