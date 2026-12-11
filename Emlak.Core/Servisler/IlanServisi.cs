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
    private readonly List<Ilan> _ilanlar;
    private readonly IVeriDeposu _depo;
    private readonly Lock _kilit = new();   // site aynı anda birden çok kişiye açık

    public IlanServisi(IVeriDeposu depo)
    {
        _depo = depo;
        _ilanlar = depo.IlanlariOku();
        var numarayla = _ilanlar.ToDictionary(i => i.Id);
        foreach (var (ilanId, dosya) in depo.FotograflariOku())
            if (numarayla.TryGetValue(ilanId, out var ilan)) ilan.FotografEkle(dosya);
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
            if (_ilanlar.Any(i => i.Id == ilan.Id))
                throw new InvalidOperationException($"{ilan.Id} numaralı ilan zaten var.");
            _depo.IlanYaz(ilan);
            _ilanlar.Add(ilan);
        }
    }

    /// <summary>Formdan yeni ilan üretir, sıradaki numarayı verir ve yayına alır.</summary>
    public Ilan Ekle(Kullanici ekleyen, IlanFormu form, IReadOnlyList<string>? fotograflar = null)
    {
        YetkiIste(ekleyen, ekleyen.IlanEkleyebilir, "ilan ekleyemez");
        lock (_kilit)
        {
            var ilan = IlanFabrikasi.Olustur(_ilanlar.Select(i => i.Id).DefaultIfEmpty().Max() + 1, form);
            foreach (var dosya in fotograflar ?? []) ilan.FotografEkle(dosya);
            _depo.IlanYaz(ilan);
            _depo.FotograflariYaz(ilan.Id, ilan.Fotograflar);
            _ilanlar.Add(ilan);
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

    public void Kapat(Kullanici kapatan, Ilan ilan)
    {
        YetkiIste(kapatan, kapatan.PaneliGorebilir, "ilan kapatamaz");
        ilan.Kapat();
        _depo.IlanYaz(ilan);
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
