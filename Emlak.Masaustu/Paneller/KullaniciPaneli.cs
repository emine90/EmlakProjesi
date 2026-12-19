using DevExpress.Data;
using Emlak.Core.Servisler;
using Emlak.Masaustu.Formlar;

namespace Emlak.Masaustu.Paneller;

/// <summary>Kayıtlı hesaplar (yalnızca yönetici görür).</summary>
public sealed class KullaniciPaneli : TabloPaneli<KullaniciSatiri>
{
    private readonly KullaniciServisi _kullanicilar;

    public KullaniciPaneli(KullaniciServisi kullanicilar) : base("Kullanıcılarda ara (isim, e-posta)...")
    {
        _kullanicilar = kullanicilar;

        Kolon(nameof(KullaniciSatiri.No), "No", 60);
        var ad = Kolon(nameof(KullaniciSatiri.AdSoyad), "Ad soyad", 220);
        ad.Summary.Add(SummaryItemType.Count, nameof(KullaniciSatiri.AdSoyad), "{0} hesap");
        Kolon(nameof(KullaniciSatiri.Eposta), "E-posta", 280);
        Kolon(nameof(KullaniciSatiri.Rol), "Rol", 120);
        Kolon(nameof(KullaniciSatiri.Yetki), "Yetki", 160);
    }

    protected override IEnumerable<KullaniciSatiri> Satirlar() => _kullanicilar.Tumu.Select(k => new KullaniciSatiri(k));

    protected override object Anahtar(KullaniciSatiri satir) => satir.No;
}
