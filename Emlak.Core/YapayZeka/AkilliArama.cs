using System.Globalization;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Core.YapayZeka;

/// <summary>Modelin anladığı filtre ve bunun okunur özeti ("Malatya · Konut · en çok 3.000.000 TL").</summary>
public sealed record AkilliAramaSonucu(IlanFiltresi Filtre, string Ozet);

/// <summary>
/// YAPAY ZEKÂ İLE DOĞAL DİLDE ARAMA: "Malatya'da 3 milyonun altında bahçeli ev" gibi bir cümleyi
/// sitedeki filtrelere (şehir, kategori, fiyat aralığı, oda...) çevirir. Arama yine kendi veritabanımızda yapılır;
/// model yalnızca cümleyi anlamakta kullanılır, ilan uydurmaz.
/// </summary>
public sealed class AkilliArama(GeminiIstemcisi istemci) : YapayZekaGorevi<string, AkilliAramaSonucu>(istemci)
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    protected override YanitBicimi Bicim => YanitBicimi.Json;
    protected override double Sicaklik => 0;   // aynı cümle hep aynı filtreyi versin

    protected override string Talimat => """
        Bir emlak sitesinin arama kutusuna yazılan Türkçe cümleyi filtrelere çeviriyorsun.
        Yalnızca şu alanları içeren bir JSON nesnesi döndür; cümlede geçmeyen alan null olsun:
        {
          "kategori": "Konut" | "Arsa" | "İş Yeri" | null,      // ev, daire, villa, rezidans = Konut; dükkân, ofis, mağaza = İş Yeri
          "tur": "Satılık" | "Kiralık" | null,
          "sehir": Türkiye'nin 81 ilinden biri, Türkçe yazımıyla (ör. "İstanbul", "Elazığ") | null,
          "enAzFiyat": TL cinsinden sayı | null,
          "enCokFiyat": TL cinsinden sayı | null,                 // "3 milyon" = 3000000, "500 bin" = 500000, "altında" = enCokFiyat
          "enAzMetreKare": sayı | null,
          "enAzOda": sayı | null,                                 // "3+1" = 3
          "arama": ilçe adı ya da ilan başlığında geçebilecek TEK bir anahtar kelime (ör. "Kadıköy", "bahçeli") | null
        }
        Açıklama, yorum ya da başka alan ekleme. Emin olmadığın alanı null bırak.
        """;

    protected override void Dogrula(string cumle)
    {
        if (string.IsNullOrWhiteSpace(cumle)) throw new ArgumentException("Ne aradığını bir cümleyle yaz.");
        if (cumle.Length > 300) throw new ArgumentException("Arama cümlesi en çok 300 karakter olabilir.");
    }

    public override string MesajOlustur(string cumle) => "Arama cümlesi: " + cumle.Trim();

    public override AkilliAramaSonucu Cozumle(string yanit, string cumle)
    {
        var j = JsonOku(yanit);
        var enAz = Sayi(j, "enAzFiyat");
        var enCok = Sayi(j, "enCokFiyat");
        if (enAz is not null && enCok is not null && enAz > enCok) (enAz, enCok) = (enCok, enAz);

        // Modelin cevabı olduğu gibi kullanılmaz: her alan bizim bildiğimiz değerlerle denetlenir.
        var filtre = new IlanFiltresi
        {
            Kategori = KategoriBul(Yazi(j, "kategori")),
            Tur = Yazi(j, "tur") switch
            {
                { } t when Ayni(t, "Satılık") => IlanTuru.Satilik,
                { } t when Ayni(t, "Kiralık") => IlanTuru.Kiralik,
                _ => null
            },
            Sehir = SehirBul(Yazi(j, "sehir")),
            EnAzFiyat = enAz,
            EnCokFiyat = enCok,
            EnAzMetreKare = (double?)Sayi(j, "enAzMetreKare"),
            EnAzOda = Sayi(j, "enAzOda") is { } oda ? (int)Math.Min(oda, 20) : null,
            Arama = Yazi(j, "arama") is { Length: <= 40 } a ? a : null
        };
        return new AkilliAramaSonucu(filtre, Ozetle(filtre));
    }

    /// <summary>Filtrenin insanların okuyacağı kısa hali.</summary>
    public static string Ozetle(IlanFiltresi f)
    {
        var parcalar = new List<string>();
        if (f.Sehir is not null) parcalar.Add(f.Sehir);
        if (f.Kategori is not null) parcalar.Add(f.Kategori);
        if (f.Tur is not null) parcalar.Add(f.Tur == IlanTuru.Satilik ? "Satılık" : "Kiralık");
        if (f.EnAzOda is not null) parcalar.Add($"en az {f.EnAzOda}+1");
        if (f.EnAzMetreKare is not null) parcalar.Add($"en az {f.EnAzMetreKare:N0} m²");
        if (f.EnAzFiyat is not null) parcalar.Add($"en az {f.EnAzFiyat.Value.ToString("N0", Tr)} TL");
        if (f.EnCokFiyat is not null) parcalar.Add($"en çok {f.EnCokFiyat.Value.ToString("N0", Tr)} TL");
        if (f.Arama is not null) parcalar.Add($"\"{f.Arama}\"");
        return parcalar.Count == 0 ? "Tüm ilanlar" : string.Join(" · ", parcalar);
    }

    private static string? KategoriBul(string? k) => k switch
    {
        null => null,
        _ when Ayni(k, "Konut") => "Konut",
        _ when Ayni(k, "Arsa") => "Arsa",
        _ when Ayni(k, "İş Yeri") || Ayni(k, "İşyeri") || Ayni(k, "Is Yeri") => "İş Yeri",
        _ => null
    };

    private static string? SehirBul(string? s) =>
        s is null ? null : Sehirler.Tumu.FirstOrDefault(il => Ayni(il, s));

    private static bool Ayni(string a, string b) =>
        string.Compare(a.Trim(), b.Trim(), Tr, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
}
