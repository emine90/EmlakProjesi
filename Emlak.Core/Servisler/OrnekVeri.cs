using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

// Sunum için uydurma ilanlar; fiyatlar gerçek piyasa değeri değildir.
public static class OrnekVeri
{
    /// <summary>İlanları depodan yükler; depo boşsa örnek ilanları ekler.</summary>
    public static IlanServisi Olustur(IVeriDeposu depo)
    {
        var servis = new IlanServisi(depo);
        if (servis.Tumu.Count > 0) return servis;

        var yonetici = new Yonetici(1, "Örnek Yönetici", "yonetici@ornek.test");
        Ilan[] ilanlar =
        [
            new Konut(1, "Deniz manzaralı aile dairesi", IlanTuru.Satilik, 9_500_000, 145, "İstanbul", "Kadıköy", 40.9903, 29.0290, 3, 5, false),
            new Konut(2, "Metroya yakın eşyalı daire", IlanTuru.Kiralik, 32_000, 65, "İstanbul", "Şişli", 41.0602, 28.9877, 1, 12, true),
            new Konut(3, "Bahçeli müstakil ev", IlanTuru.Satilik, 6_200_000, 210, "Malatya", "Battalgazi", 38.4220, 38.3650, 4, 8, false),
            new Konut(4, "Üniversiteye yakın öğrenci evi", IlanTuru.Kiralik, 14_000, 80, "Malatya", "Battalgazi", 38.3340, 38.4390, 2, 15, true),
            new Konut(5, "Körfez manzaralı yeni daire", IlanTuru.Satilik, 7_800_000, 120, "İzmir", "Karşıyaka", 38.4610, 27.1120, 3, 1, false),
            new Arsa(6, "Yatırımlık imarlı arsa", IlanTuru.Satilik, 3_400_000, 500, "Malatya", "Yeşilyurt", 38.2960, 38.2480, true),
            new Arsa(7, "Kayısı bahçesi yanında arazi", IlanTuru.Satilik, 1_900_000, 2400, "Malatya", "Akçadağ", 38.3390, 37.9710, false),
            new IsYeri(8, "Cadde üstü dükkân", IlanTuru.Kiralik, 45_000, 90, "Ankara", "Çankaya", 39.9110, 32.8590, "Mağaza"),
            new IsYeri(9, "Plaza katında ofis", IlanTuru.Satilik, 12_500_000, 180, "Ankara", "Çankaya", 39.9080, 32.7790, "Ofis")
        ];
        foreach (var ilan in ilanlar) servis.Ekle(yonetici, ilan);
        return servis;
    }
}
