using Emlak.Core.Servisler;
using Emlak.Core.YapayZeka;

namespace Emlak.Masaustu;

/// <summary>Formların ihtiyaç duyduğu servisleri tek yerde toplar.</summary>
public sealed class UygulamaServisleri(IlanServisi ilanlar, KullaniciServisi kullanicilar, IVeriDeposu depo)
{
    public IlanServisi Ilanlar { get; } = ilanlar;
    public KullaniciServisi Kullanicilar { get; } = kullanicilar;
    public RandevuServisi Randevular { get; } = new(depo, ilanlar);

    /// <summary>Tüm yapay zekâ özellikleri; anahtar GEMINI_API_KEY ortam değişkeninden okunur.</summary>
    public EmlakAsistani Asistan { get; } = EmlakAsistani.Olustur();

    /// <summary>Yapay zekâ ile ilan açıklaması (asistanla aynı bağlantıyı kullanır).</summary>
    public IlanYazari Yazari => Asistan.AciklamaYazari;
}
