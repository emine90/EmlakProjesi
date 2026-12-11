namespace Emlak.Core.Modeller;

public abstract class Kullanici(int id, string adSoyad, string eposta)
{
    private readonly Dictionary<int, IFavorilenebilir> _favoriler = [];

    public int Id { get; } = id;
    public string AdSoyad { get; } = adSoyad;
    public string Eposta { get; } = eposta;

    public IReadOnlyCollection<IFavorilenebilir> Favoriler => _favoriler.Values;

    /// <summary>Favorideyse çıkarır, değilse ekler. Sonuçta favorideyse true döner.</summary>
    public bool FavoriDegistir(IFavorilenebilir oge) =>
        !_favoriler.Remove(oge.Id) && _favoriler.TryAdd(oge.Id, oge);

    public abstract string Rol { get; }
    public virtual bool IlanEkleyebilir => false;
    public virtual bool PaneliGorebilir => false;
}

public class Musteri(int id, string adSoyad, string eposta) : Kullanici(id, adSoyad, eposta)
{
    public override string Rol => "Müşteri";
}

public class Danisman(int id, string adSoyad, string eposta) : Kullanici(id, adSoyad, eposta)
{
    public override string Rol => "Danışman";
    public override bool IlanEkleyebilir => true;
}

// ÇOK SEVİYELİ KALITIM: yönetici, danışmanın her yetkisine sahiptir ve paneli de görür.
public class Yonetici(int id, string adSoyad, string eposta) : Danisman(id, adSoyad, eposta)
{
    public override string Rol => "Yönetici";
    public override bool PaneliGorebilir => true;
}
