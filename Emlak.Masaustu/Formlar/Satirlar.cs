using System.Globalization;
using Emlak.Core.Modeller;

namespace Emlak.Masaustu.Formlar;

/// <summary>Randevu tablosundaki ve raporundaki bir satır.</summary>
public sealed class RandevuSatiri(Randevu randevu)
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public Randevu Randevu { get; } = randevu;
    public DateTime Zaman => Randevu.Zaman;
    public string Gun => Randevu.Zaman.ToString("dd.MM.yyyy dddd", Tr);
    public string Saat => Randevu.Zaman.ToString("HH:mm", Tr);
    public int IlanNo => Randevu.Ilan.Id;
    public string Ilan => Randevu.IlanBasligi;
    public string Sehir => Randevu.Ilan.Sehir;
    public string AdSoyad => Randevu.AdSoyad;
    public string Telefon => Randevu.Telefon;
    public bool Yaklasan => Randevu.Zaman > DateTime.Now;
    public string Durum => Yaklasan ? "Yaklaşan" : "Geçti";
}

/// <summary>Kullanıcı tablosundaki bir satır. Parola özeti gibi bilgiler burada yer almaz.</summary>
public sealed class KullaniciSatiri(Kullanici kullanici)
{
    public Kullanici Kullanici { get; } = kullanici;
    public int No => Kullanici.Id;
    public string AdSoyad => Kullanici.AdSoyad;
    public string Eposta => Kullanici.Eposta;
    public string Rol => Kullanici.Rol;
    public string Yetki => Kullanici switch   // çok biçimlilik: yetkiler sınıfın kendisinden gelir
    {
        { PaneliGorebilir: true } => "Her şey",
        { IlanEkleyebilir: true } => "İlan ve randevu",
        _ => "Yalnızca site"
    };
}
