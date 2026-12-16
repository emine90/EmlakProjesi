using System.Globalization;
using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

public record IlanFiltresi
{
    public string? Arama { get; init; }
    public string? Kategori { get; init; }
    public string? Sehir { get; init; }
    public IlanTuru? Tur { get; init; }
    public decimal? EnAzFiyat { get; init; }
    public decimal? EnCokFiyat { get; init; }
    public double? EnAzMetreKare { get; init; }
    public int? EnAzOda { get; init; }
}

public class IlanServisi
{
    private readonly Onbellek<Ilan> _onbellek;
    private readonly IVeriDeposu _depo;
    private readonly Lock _kilit = new();   // site aynı anda birden çok kişiye açık

    public IlanServisi(IVeriDeposu depo)
    {
        _depo = depo;
        _onbellek = new Onbellek<Ilan>(() => depo.Surum, Yukle);
    }

    private List<Ilan> _ilanlar => _onbellek.Liste;

    private List<Ilan> Yukle()
    {
        var ilanlar = _depo.IlanlariOku();
        var numarayla = ilanlar.ToDictionary(i => i.Id);
        foreach (var (ilanId, dosya) in _depo.FotograflariOku())
            if (numarayla.TryGetValue(ilanId, out var ilan)) ilan.FotografEkle(dosya);
        return ilanlar;
    }

    public Ilan? Bul(int id)
    {
        lock (_kilit) return _ilanlar.FirstOrDefault(i => i.Id == id);
    }

    public IReadOnlyList<Ilan> Tumu
    {
        get { lock (_kilit) return _ilanlar.ToList(); }
    }

    public void Ekle(Kullanici ekleyen, Ilan ilan)
    {
        YetkiIste(ekleyen, ekleyen.IlanEkleyebilir, "ilan ekleyemez");
        lock (_kilit)
        {
            var liste = _ilanlar;   // kayıttan sonra liste yeniden okunabileceği için önce alınır
            if (liste.Any(i => i.Id == ilan.Id))
                throw new InvalidOperationException($"{ilan.Id} numaralı ilan zaten var.");
            _depo.IlanYaz(ilan);
            liste.Add(ilan);
        }
    }

    /// <summary>Formdan yeni ilan üretir, sıradaki numarayı verir ve yayına alır.</summary>
    public Ilan Ekle(Kullanici ekleyen, IlanFormu form, IReadOnlyList<string>? fotograflar = null)
    {
        YetkiIste(ekleyen, ekleyen.IlanEkleyebilir, "ilan ekleyemez");
        lock (_kilit)
        {
            var liste = _ilanlar;   // kayıttan sonra liste yeniden okunabileceği için önce alınır
            var ilan = IlanFabrikasi.Olustur(liste.Select(i => i.Id).DefaultIfEmpty().Max() + 1, form);
            foreach (var dosya in fotograflar ?? []) ilan.FotografEkle(dosya);
            _depo.IlanYaz(ilan);
            _depo.FotograflariYaz(ilan.Id, ilan.Fotograflar);
            liste.Add(ilan);
            return ilan;
        }
    }

    /// <summary>Yayındaki ilanın fotoğraflarını değiştirir; listeden çıkan dosya adlarını döndürür.</summary>
    public List<string> FotograflariGuncelle(Kullanici duzenleyen, Ilan ilan, IReadOnlyList<string> yeniler)
    {
        YetkiIste(duzenleyen, duzenleyen.IlanEkleyebilir, "fotoğraf düzenleyemez");
        lock (_kilit)
        {
            var cikanlar = ilan.Fotograflar.Except(yeniler).ToList();
            ilan.FotograflariDegistir(yeniler);
            _depo.FotograflariYaz(ilan.Id, ilan.Fotograflar);
            return cikanlar;
        }
    }

    /// <summary>İlanın bilgilerini değiştirir. Kategori de değişebilir; numara, fotoğraflar ve yayın durumu korunur.</summary>
    public Ilan Guncelle(Kullanici duzenleyen, int ilanId, IlanFormu form)
    {
        YetkiIste(duzenleyen, duzenleyen.IlanEkleyebilir, "ilan düzenleyemez");
        lock (_kilit)
        {
            var liste = _ilanlar;   // kayıttan sonra liste yeniden okunabileceği için önce alınır
            var eski = liste.FirstOrDefault(i => i.Id == ilanId)
                ?? throw new InvalidOperationException("İlan bulunamadı; başka biri silmiş olabilir.");
            var yeni = IlanFabrikasi.Olustur(ilanId, form);   // kurallara uymayan bilgi burada reddedilir
            yeni.FotograflariDegistir(eski.Fotograflar.ToList());
            if (eski.Durum == IlanDurumu.Kapandi) yeni.Kapat();
            _depo.IlanYaz(yeni);
            liste[liste.IndexOf(eski)] = yeni;
            return yeni;
        }
    }

    /// <summary>İlanı ve ona bağlı randevu, favori ve fotoğraf kayıtlarını kalıcı olarak siler.
    /// Diskten silinmesi gereken fotoğraf dosyalarının adlarını döndürür.</summary>
    public List<string> Sil(Kullanici silen, int ilanId)
    {
        YetkiIste(silen, silen.PaneliGorebilir, "ilan silemez");
        lock (_kilit)
        {
            var liste = _ilanlar;   // kayıttan sonra liste yeniden okunabileceği için önce alınır
            var ilan = liste.FirstOrDefault(i => i.Id == ilanId)
                ?? throw new InvalidOperationException("İlan bulunamadı; zaten silinmiş olabilir.");
            _depo.IlanSil(ilanId);
            liste.Remove(ilan);
            return ilan.Fotograflar.ToList();
        }
    }

    public void Kapat(Kullanici kapatan, Ilan ilan)
    {
        YetkiIste(kapatan, kapatan.PaneliGorebilir, "ilan kapatamaz");
        lock (_kilit)
        {
            ilan.Kapat();
            _depo.IlanYaz(ilan);
        }
    }

    private static void YetkiIste(Kullanici kisi, bool yetkili, string islem)
    {
        if (!yetkili) throw new UnauthorizedAccessException($"{kisi.Rol} {islem}.");
    }

    public List<Ilan> Ara(IlanFiltresi f) => Tumu
        .Where(i => i.Durum == IlanDurumu.Yayinda)
        .Where(i => string.IsNullOrWhiteSpace(f.Arama)
                 || Icerir(i.Baslik, f.Arama) || Icerir(i.Ilce, f.Arama) || Icerir(i.Sehir, f.Arama))
        .Where(i => f.Kategori is null || i.Kategori == f.Kategori)
        .Where(i => f.Sehir is null || i.Sehir == f.Sehir)
        .Where(i => f.Tur is null || i.Tur == f.Tur)
        .Where(i => f.EnAzFiyat is null || i.Fiyat >= f.EnAzFiyat)
        .Where(i => f.EnCokFiyat is null || i.Fiyat <= f.EnCokFiyat)
        .Where(i => f.EnAzMetreKare is null || i.MetreKare >= f.EnAzMetreKare)
        // Oda sayısı yalnızca konutta vardır.
        .Where(i => f.EnAzOda is null || (i is Konut k && k.OdaSayisi >= f.EnAzOda))
        .OrderBy(i => i.Fiyat)
        .ToList();

    // Türkçe büyük/küçük harf kuralıyla arar ("İZMİR" ile "izmir" eşleşir).
    private static bool Icerir(string metin, string aranan) =>
        CultureInfo.GetCultureInfo("tr-TR").CompareInfo
            .IndexOf(metin, aranan.Trim(), CompareOptions.IgnoreCase) >= 0;
}
