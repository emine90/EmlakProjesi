namespace Emlak.Core.Modeller;

// KALITIM: üç sınıf da Ilan'dan türer, ortak özellikleri tekrar yazmaz.

public class Konut(int id, string baslik, IlanTuru tur, decimal fiyat, double metreKare,
                   string sehir, string ilce, double enlem, double boylam,
                   int odaSayisi, int binaYasi, bool esyali)
    : Ilan(id, baslik, tur, fiyat, metreKare, sehir, ilce, enlem, boylam)
{
    public int OdaSayisi { get; } = odaSayisi;
    public int BinaYasi { get; } = binaYasi;
    public bool Esyali { get; } = esyali;

    public override string Kategori => "Konut";
    public override string Ozet => $"{OdaSayisi}+1, {MetreKare:0.#} m², {BinaYasi} yaşında bina";
    protected override decimal SatisKomisyonOrani => 0.02m;

    public override IReadOnlyDictionary<string, string> KarsilastirmaBilgileri() =>
        new Dictionary<string, string>(base.KarsilastirmaBilgileri())
        {
            ["Oda"] = $"{OdaSayisi}+1",
            ["Bina yaşı"] = BinaYasi.ToString(),
            ["Eşyalı"] = Esyali ? "Evet" : "Hayır"
        };
}

public class Arsa(int id, string baslik, IlanTuru tur, decimal fiyat, double metreKare,
                  string sehir, string ilce, double enlem, double boylam,
                  bool imarli)
    : Ilan(id, baslik, tur, fiyat, metreKare, sehir, ilce, enlem, boylam)
{
    public bool Imarli { get; } = imarli;

    public override string Kategori => "Arsa";
    public override string Ozet => $"{MetreKare:0.#} m², {(Imarli ? "imarlı" : "imarsız")}";

    // İmarsız arsanın satışı daha zahmetli olduğu için oranı yüksektir.
    protected override decimal SatisKomisyonOrani => Imarli ? 0.03m : 0.04m;

    public override IReadOnlyDictionary<string, string> KarsilastirmaBilgileri() =>
        new Dictionary<string, string>(base.KarsilastirmaBilgileri())
        {
            ["İmar"] = Imarli ? "İmarlı" : "İmarsız"
        };
}

public class IsYeri(int id, string baslik, IlanTuru tur, decimal fiyat, double metreKare,
                    string sehir, string ilce, double enlem, double boylam,
                    string kullanimAmaci)
    : Ilan(id, baslik, tur, fiyat, metreKare, sehir, ilce, enlem, boylam)
{
    public string KullanimAmaci { get; } = kullanimAmaci;

    public override string Kategori => "İş Yeri";
    public override string Ozet => $"{KullanimAmaci}, {MetreKare:0.#} m²";
    protected override decimal SatisKomisyonOrani => 0.025m;

    public override IReadOnlyDictionary<string, string> KarsilastirmaBilgileri() =>
        new Dictionary<string, string>(base.KarsilastirmaBilgileri())
        {
            ["Kullanım"] = KullanimAmaci
        };
}
