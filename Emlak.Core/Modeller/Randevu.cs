namespace Emlak.Core.Modeller;

public class Randevu
{
    public Randevu(Ilan ilan, string adSoyad, string telefon, DateTime zaman)
    {
        if (string.IsNullOrWhiteSpace(adSoyad)) throw new ArgumentException("Adını yazmalısın.");
        if (telefon.Count(char.IsDigit) is < 10 or > 13) throw new ArgumentException("Telefon numarası eksik ya da hatalı.");
        if (zaman <= DateTime.Now) throw new ArgumentException("Geçmiş bir zamana randevu alınamaz.");

        (Ilan, AdSoyad, Telefon, Zaman) = (ilan, adSoyad.Trim(), telefon.Trim(), zaman);
    }

    // Kayıtlı randevuyu geri yüklerken denetim yapılmaz; zamanı geçmiş olabilir.
    private Randevu(Ilan ilan, DateTime zaman, string adSoyad, string telefon) =>
        (Ilan, AdSoyad, Telefon, Zaman) = (ilan, adSoyad, telefon, zaman);

    public static Randevu Yukle(Ilan ilan, string adSoyad, string telefon, DateTime zaman) =>
        new(ilan, zaman, adSoyad, telefon);

    public Ilan Ilan { get; }
    public string IlanBasligi => Ilan.Baslik;
    public string AdSoyad { get; }
    public string Telefon { get; }
    public DateTime Zaman { get; }
}
