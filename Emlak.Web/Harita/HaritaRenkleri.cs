using System.Globalization;
using Emlak.Core.Harita;

namespace Emlak.Web.Harita;

public record HaritaNoktasi(string Il, double Enlem, double Boylam);

public static class HaritaRenkleri
{
    // Her coğrafi bölgenin kendi rengi var; komşu iller aynı rengin açık-koyu tonlarını alır.
    public static readonly IReadOnlyDictionary<string, string> Bolgeler = new Dictionary<string, string>
    {
        ["Marmara"] = "#8B7CF6",
        ["Ege"] = "#22B8C7",
        ["Akdeniz"] = "#FF8A5B",
        ["İç Anadolu"] = "#F5B83D",
        ["Karadeniz"] = "#3DB27E",
        ["Doğu Anadolu"] = "#4F8DF0",
        ["Güneydoğu Anadolu"] = "#F0648F"
    };

    private static readonly Dictionary<string, string> IlRengi = TurkiyeSekli.Iller
        .GroupBy(i => i.Bolge)
        .SelectMany(g => g.Select((il, sira) => (il.Ad, Renk: Acik(Bolgeler[g.Key], (sira % 3) * 0.17))))
        .ToDictionary(x => x.Ad, x => x.Renk);

    private static readonly Dictionary<string, IlSekli> Sekiller = TurkiyeSekli.Iller.ToDictionary(i => i.Ad);

    public static string Renk(string il) => IlRengi.GetValueOrDefault(il, "#C9C4E8");

    public static IlSekli? Sekil(string? il) => il is not null && Sekiller.TryGetValue(il, out var s) ? s : null;

    /// <summary>SVG için sayı: Türkçe virgül yerine her zaman nokta.</summary>
    public static string S(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Acik(string hex, double oran)
    {
        int Kanal(int i) => Convert.ToInt32(hex.Substring(i, 2), 16);
        int Karistir(int k) => (int)Math.Round(k + (255 - k) * oran);
        return $"#{Karistir(Kanal(1)):X2}{Karistir(Kanal(3)):X2}{Karistir(Kanal(5)):X2}";
    }
}
