namespace Emlak.Core.Modeller;

// ARAYÜZ (interface): bir sınıfın hangi yetenekleri sunacağını söyler, nasıl yapacağını söylemez.

public interface IFavorilenebilir
{
    int Id { get; }
    string Baslik { get; }
}

public interface IKarsilastirilabilir
{
    /// <summary>Karşılaştırma tablosunun satırları: özellik adı ve değeri.</summary>
    IReadOnlyDictionary<string, string> KarsilastirmaBilgileri();
}

public enum IlanTuru { Satilik, Kiralik }
public enum IlanDurumu { Yayinda, Kapandi }
