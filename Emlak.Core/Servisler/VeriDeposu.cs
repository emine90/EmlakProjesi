using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

public record KullaniciKaydi(int Id, string AdSoyad, string Eposta, string Rol, string SifreOzeti);

// BAĞIMLILIĞIN TERSİNE ÇEVRİLMESİ: servisler veritabanını değil yalnızca bu arayüzü tanır.
// SQLite yerine başka bir veritabanı istenirse bu arayüzü uygulayan yeni bir sınıf yeter.
public interface IVeriDeposu
{
    /// <summary>Veri her değiştiğinde değişen bir sayı. Başka bir uygulama (web ya da masaüstü)
    /// veriyi değiştirdiğinde bellekteki listelerin yeniden okunması için kullanılır.</summary>
    long Surum { get; }

    List<Ilan> IlanlariOku();
    void IlanYaz(Ilan ilan);
    void IlanSil(int ilanId);

    List<(int IlanId, string Dosya)> FotograflariOku();
    void FotograflariYaz(int ilanId, IReadOnlyList<string> dosyalar);

    List<Randevu> RandevulariOku(IReadOnlyList<Ilan> ilanlar);
    void RandevuYaz(Randevu randevu);
    void RandevuSil(int ilanId, DateTime zaman);

    List<KullaniciKaydi> KullanicilariOku();
    void KullaniciYaz(KullaniciKaydi kayit);
    void KullaniciSil(int kullaniciId);

    List<int> FavorileriOku(int kullaniciId);
    void FavoriYaz(int kullaniciId, int ilanId, bool ekle);
}

/// <summary>Hiçbir şeyi kalıcı saklamaz; denemeler için.</summary>
public class BellekDeposu : IVeriDeposu
{
    public long Surum => 0;
    public List<Ilan> IlanlariOku() => [];
    public void IlanYaz(Ilan ilan) { }
    public void IlanSil(int ilanId) { }
    public List<(int IlanId, string Dosya)> FotograflariOku() => [];
    public void FotograflariYaz(int ilanId, IReadOnlyList<string> dosyalar) { }
    public List<Randevu> RandevulariOku(IReadOnlyList<Ilan> ilanlar) => [];
    public void RandevuYaz(Randevu randevu) { }
    public void RandevuSil(int ilanId, DateTime zaman) { }
    public List<KullaniciKaydi> KullanicilariOku() => [];
    public void KullaniciYaz(KullaniciKaydi kayit) { }
    public void KullaniciSil(int kullaniciId) { }
    public List<int> FavorileriOku(int kullaniciId) => [];
    public void FavoriYaz(int kullaniciId, int ilanId, bool ekle) { }
}
