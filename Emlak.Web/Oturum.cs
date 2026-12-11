using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Web;

// Her ziyaretçinin kendi oturumu.
public class Oturum(KullaniciServisi kullanicilar, IlanServisi ilanlar, IVeriDeposu depo)
{
    private static Musteri Misafir => new(0, "Misafir", "");
    private Kullanici _aktif = Misafir;

    public bool GirisYapildi => _aktif.Id != 0;
    public event Action? Degisti;

    public Kullanici Aktif
    {
        get
        {
            // Yönetici rolü değiştirdiyse bir sonraki işlemde yeni rol geçerli olsun.
            if (GirisYapildi && kullanicilar.Bul(_aktif.Id) is { } guncel && guncel.Rol != _aktif.Rol) Yukle(guncel);
            return _aktif;
        }
    }

    public void GirisYap(Kullanici kisi)
    {
        Yukle(kisi);
        Degisti?.Invoke();
    }

    public void CikisYap()
    {
        _aktif = Misafir;
        Degisti?.Invoke();
    }

    public void FavoriDegistir(Ilan ilan)
    {
        bool favoride = Aktif.FavoriDegistir(ilan);
        if (GirisYapildi) depo.FavoriYaz(_aktif.Id, ilan.Id, favoride);
    }

    private void Yukle(Kullanici kisi)
    {
        var idler = depo.FavorileriOku(kisi.Id).ToHashSet();
        foreach (var ilan in ilanlar.Tumu.Where(i => idler.Contains(i.Id))) kisi.FavoriDegistir(ilan);
        _aktif = kisi;
    }
}
