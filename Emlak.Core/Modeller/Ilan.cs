using System.Globalization;

namespace Emlak.Core.Modeller;

// SOYUTLAMA: "new Ilan()" yazılamaz. Her ilan mutlaka bir Konut, Arsa ya da IsYeri'dir.
public abstract class Ilan : IFavorilenebilir, IKarsilastirilabilir
{
    protected static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public const int EnCokFotograf = 8;
    public const int EnUzunAciklama = 2000;

    private readonly List<FiyatKaydi> _fiyatGecmisi = [];
    private readonly List<string> _fotograflar = [];

    protected Ilan(int id, string baslik, IlanTuru tur, decimal fiyat, double metreKare,
                   string sehir, string ilce, double enlem, double boylam)
    {
        if (string.IsNullOrWhiteSpace(baslik))
            throw new ArgumentException("İlan başlığı boş olamaz.", nameof(baslik));
        if (metreKare <= 0)
            throw new ArgumentOutOfRangeException(nameof(metreKare), "Metrekare sıfırdan büyük olmalı.");

        Id = id;
        Baslik = baslik;
        Tur = tur;
        MetreKare = metreKare;
        Sehir = YerAdi(sehir);
        Ilce = YerAdi(ilce);
        Enlem = enlem;
        Boylam = boylam;
        FiyatGuncelle(fiyat);
    }

    public int Id { get; }
    public string Baslik { get; }
    public IlanTuru Tur { get; }
    public double MetreKare { get; }
    public string Sehir { get; }
    public string Ilce { get; }
    public double Enlem { get; }
    public double Boylam { get; }
    public IlanDurumu Durum { get; private set; } = IlanDurumu.Yayinda;

    // KAPSÜLLEME: fiyat dışarıdan okunur ama yalnızca FiyatGuncelle() ile değişir.
    public decimal Fiyat { get; private set; }
    public IReadOnlyList<FiyatKaydi> FiyatGecmisi => _fiyatGecmisi;
    public decimal MetreKareFiyati => Math.Round(Fiyat / (decimal)MetreKare, 2);

    // "  malatya" ve "MALATYA" hep "Malatya" olarak saklanır; yoksa filtrede ayrı şehir sayılırlar.
    private static string YerAdi(string ad) => Tr.TextInfo.ToTitleCase(Tr.TextInfo.ToLower(ad.Trim()));

    public void FiyatGuncelle(decimal yeniFiyat)
    {
        if (Durum == IlanDurumu.Kapandi)
            throw new InvalidOperationException("Kapanmış ilanın fiyatı değiştirilemez.");
        if (yeniFiyat <= 0)
            throw new ArgumentOutOfRangeException(nameof(yeniFiyat), "Fiyat sıfırdan büyük olmalı.");
        if (yeniFiyat == Fiyat) return;

        Fiyat = yeniFiyat;
        _fiyatGecmisi.Add(new FiyatKaydi(DateTime.Now, yeniFiyat));
    }

    public void Kapat() => Durum = IlanDurumu.Kapandi;

    /// <summary>İlanın serbest metin açıklaması (elle ya da yapay zekâ ile yazılır).</summary>
    public string Aciklama { get; private set; } = "";

    public void AciklamaDegistir(string? metin)
    {
        var temiz = (metin ?? "").Trim();
        if (temiz.Length > EnUzunAciklama)
            throw new ArgumentException($"Açıklama en çok {EnUzunAciklama} karakter olabilir.", nameof(metin));
        Aciklama = temiz;
    }

    /// <summary>İlanın fotoğraflarının dosya adları; ilki kapak fotoğrafıdır.</summary>
    public IReadOnlyList<string> Fotograflar => _fotograflar;

    /// <summary>Fotoğrafların tamamını yeni listeyle değiştirir (ekleme, silme ve sıralama için).</summary>
    public void FotograflariDegistir(IReadOnlyList<string> dosyalar)
    {
        if (dosyalar.Count > EnCokFotograf)
            throw new InvalidOperationException($"Bir ilana en çok {EnCokFotograf} fotoğraf eklenebilir.");
        _fotograflar.Clear();
        _fotograflar.AddRange(dosyalar);
    }

    public void FotografEkle(string dosya)
    {
        if (_fotograflar.Count >= EnCokFotograf)
            throw new InvalidOperationException($"Bir ilana en çok {EnCokFotograf} fotoğraf eklenebilir.");
        _fotograflar.Add(dosya);
    }

    // ÇOK BİÇİMLİLİK: her alt sınıf bunları kendine göre doldurur.
    public abstract string Kategori { get; }
    public abstract string Ozet { get; }
    protected abstract decimal SatisKomisyonOrani { get; }

    // Kiralıkta bir aylık kira, satılıkta türe göre değişen oran alınır.
    public virtual decimal KomisyonHesapla() =>
        Tur == IlanTuru.Kiralik ? Fiyat : Fiyat * SatisKomisyonOrani;

    public virtual IReadOnlyDictionary<string, string> KarsilastirmaBilgileri() =>
        new Dictionary<string, string>
        {
            ["Kategori"] = Kategori,
            ["Konum"] = $"{Ilce} / {Sehir}",
            ["Fiyat"] = Fiyat.ToString("N0", Tr) + " TL",
            ["Alan"] = $"{MetreKare:0.#} m²",
            ["m² fiyatı"] = MetreKareFiyati.ToString("N0", Tr) + " TL"
        };

    public override string ToString() => $"[{Kategori}] {Baslik} - {Fiyat.ToString("N0", Tr)} TL";
}

public record FiyatKaydi(DateTime Tarih, decimal Fiyat);
