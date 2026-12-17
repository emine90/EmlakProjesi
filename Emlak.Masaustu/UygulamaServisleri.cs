using Emlak.Core.Servisler;

namespace Emlak.Masaustu;

/// <summary>Formların ihtiyaç duyduğu servisleri tek yerde toplar.</summary>
public sealed class UygulamaServisleri(IlanServisi ilanlar, KullaniciServisi kullanicilar, IVeriDeposu depo)
{
    public IlanServisi Ilanlar { get; } = ilanlar;
    public KullaniciServisi Kullanicilar { get; } = kullanicilar;
    public RandevuServisi Randevular { get; } = new(depo, ilanlar);

    /// <summary>Yapay zekâ ile ilan açıklaması; anahtar ANTHROPIC_API_KEY ortam değişkeninden okunur.</summary>
    public IlanYazari Yazari { get; } = IlanYazari.Olustur();
}
