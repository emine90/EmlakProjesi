using System.Globalization;
using System.Text;
using Emlak.Core.Modeller;

namespace Emlak.Core.YapayZeka;

public enum FiyatSeviyesi { Uygun, PiyasaSeviyesinde, Yuksek, KarsilastirmaYok }

/// <summary>Bir ilanın m² fiyatının benzer ilanlarla karşılaştırması. Tamamen bizim hesabımızdır, yapay zekâ değil.</summary>
public sealed record PiyasaKarsilastirmasi(
    string Kapsam, int BenzerSayisi, decimal IlanMetreKareFiyati,
    decimal OrtalamaMetreKareFiyati, decimal EnDusuk, decimal EnYuksek)
{
    /// <summary>İlanın m² fiyatı ortalamadan yüzde kaç farklı (+ pahalı, − ucuz).</summary>
    public decimal FarkYuzde => OrtalamaMetreKareFiyati == 0 ? 0
        : Math.Round((IlanMetreKareFiyati - OrtalamaMetreKareFiyati) / OrtalamaMetreKareFiyati * 100, 1);

    public FiyatSeviyesi Seviye => BenzerSayisi == 0 ? FiyatSeviyesi.KarsilastirmaYok
        : FarkYuzde <= -10 ? FiyatSeviyesi.Uygun
        : FarkYuzde >= 10 ? FiyatSeviyesi.Yuksek
        : FiyatSeviyesi.PiyasaSeviyesinde;

    public string SeviyeYazisi => Seviye switch
    {
        FiyatSeviyesi.Uygun => "Uygun fiyatlı",
        FiyatSeviyesi.Yuksek => "Piyasanın üzerinde",
        FiyatSeviyesi.PiyasaSeviyesinde => "Piyasa seviyesinde",
        _ => "Karşılaştırılacak benzer ilan yok"
    };

    /// <summary>
    /// Benzer ilanlar: aynı kategori ve türde (satılık/kiralık), yayında olan diğer ilanlar.
    /// Aynı şehirde en az 2 benzer yoksa Türkiye geneline bakılır.
    /// </summary>
    public static PiyasaKarsilastirmasi Hesapla(Ilan ilan, IEnumerable<Ilan> tumu)
    {
        var adaylar = tumu.Where(i => i.Id != ilan.Id && i.Durum == IlanDurumu.Yayinda
                                      && i.Kategori == ilan.Kategori && i.Tur == ilan.Tur && i.MetreKare > 0).ToList();
        var ayniSehir = adaylar.Where(i => i.Sehir == ilan.Sehir).ToList();
        var (kapsam, benzerler) = ayniSehir.Count >= 2 ? (ilan.Sehir, ayniSehir) : ("Türkiye geneli", adaylar);
        if (benzerler.Count == 0) return new(kapsam, 0, ilan.MetreKareFiyati, 0, 0, 0);
        var fiyatlar = benzerler.Select(i => i.MetreKareFiyati).ToList();
        return new(kapsam, benzerler.Count, ilan.MetreKareFiyati,
            Math.Round(fiyatlar.Average(), 0), fiyatlar.Min(), fiyatlar.Max());
    }
}

public sealed record FiyatSorusu(Ilan Ilan, PiyasaKarsilastirmasi Piyasa);

/// <summary>Hesaplanan karşılaştırma ve yapay zekânın danışmana yazdığı yorum.</summary>
public sealed record FiyatYorumu(PiyasaKarsilastirmasi Piyasa, string Yorum);

/// <summary>
/// YAPAY ZEKÂ İLE FİYAT YORUMU: hesapladığımız piyasa karşılaştırmasını danışmanın anlayacağı
/// birkaç cümleye ve somut bir öneriye çevirir. Sayılar bizden gelir; model yalnızca yorumlar.
/// </summary>
public sealed class FiyatYorumcusu(GeminiIstemcisi istemci) : YapayZekaGorevi<FiyatSorusu, FiyatYorumu>(istemci)
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    protected override string Talimat => """
        Sen Türkiye'de çalışan deneyimli bir emlak danışmanısın. Sana bir ilan ve onu benzer ilanlarla
        karşılaştıran hazır hesaplar verilecek. Ofisteki danışmana Türkçe, kısa bir değerlendirme yaz:
        - En fazla 4 cümle, ardından "Öneri:" ile başlayan tek bir cümle.
        - Yalnızca verilen sayıları kullan; yeni sayı, yüzde ya da piyasa bilgisi UYDURMA.
        - Benzer ilan sayısı azsa (5'ten az) karşılaştırmanın sınırlı olduğunu belirt.
        - Madde işareti, başlık ya da emoji kullanma.
        """;

    public override string MesajOlustur(FiyatSorusu s)
    {
        var p = s.Piyasa;
        var m = new StringBuilder();
        m.AppendLine($"İlan: {s.Ilan.Baslik} ({s.Ilan.Kategori}, {(s.Ilan.Tur == IlanTuru.Satilik ? "satılık" : "kiralık")})");
        m.AppendLine($"Konum: {s.Ilan.Ilce} / {s.Ilan.Sehir}");
        m.AppendLine($"Özellikler: {s.Ilan.Ozet}");
        m.AppendLine($"Fiyat: {s.Ilan.Fiyat.ToString("N0", Tr)} TL, m² fiyatı: {p.IlanMetreKareFiyati.ToString("N0", Tr)} TL");
        m.AppendLine($"Karşılaştırma kapsamı: {p.Kapsam}, benzer ilan sayısı: {p.BenzerSayisi}");
        if (p.BenzerSayisi > 0)
        {
            m.AppendLine($"Benzerlerin ortalama m² fiyatı: {p.OrtalamaMetreKareFiyati.ToString("N0", Tr)} TL " +
                         $"(en düşük {p.EnDusuk.ToString("N0", Tr)}, en yüksek {p.EnYuksek.ToString("N0", Tr)})");
            m.AppendLine($"Fark: %{p.FarkYuzde.ToString("0.#", Tr)} → {p.SeviyeYazisi}");
        }
        return m.ToString();
    }

    public override FiyatYorumu Cozumle(string yanit, FiyatSorusu s) => new(s.Piyasa, yanit.Trim());
}
