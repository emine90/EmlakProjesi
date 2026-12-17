using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

/// <summary>İlan ekleme formundan gelen ham bilgiler.</summary>
public class IlanFormu
{
    public string Kategori { get; set; } = "Konut";
    public IlanTuru Tur { get; set; }
    public string Baslik { get; set; } = "";
    public decimal Fiyat { get; set; }
    public double MetreKare { get; set; }
    public string? Sehir { get; set; }
    public string Ilce { get; set; } = "";
    public double Enlem { get; set; }
    public double Boylam { get; set; }
    public int OdaSayisi { get; set; } = 2;
    public int BinaYasi { get; set; }
    public bool Esyali { get; set; }
    public bool Imarli { get; set; }
    public string KullanimAmaci { get; set; } = "Mağaza";
    public string Aciklama { get; set; } = "";
}

// FABRİKA TASARIM DESENİ: hangi alt sınıfın üretileceğine tek yerde karar verilir.
public static class IlanFabrikasi
{
    public static Ilan Olustur(int id, IlanFormu f)
    {
        Ilan ilan = f.Kategori switch
        {
            "Konut" => new Konut(id, f.Baslik, f.Tur, f.Fiyat, f.MetreKare, f.Sehir ?? "", f.Ilce, f.Enlem, f.Boylam, f.OdaSayisi, f.BinaYasi, f.Esyali),
            "Arsa" => new Arsa(id, f.Baslik, f.Tur, f.Fiyat, f.MetreKare, f.Sehir ?? "", f.Ilce, f.Enlem, f.Boylam, f.Imarli),
            "İş Yeri" => new IsYeri(id, f.Baslik, f.Tur, f.Fiyat, f.MetreKare, f.Sehir ?? "", f.Ilce, f.Enlem, f.Boylam, f.KullanimAmaci),
            _ => throw new ArgumentException($"Bilinmeyen kategori: {f.Kategori}")
        };
        ilan.AciklamaDegistir(f.Aciklama);
        return ilan;
    }

    /// <summary>İlanı veritabanına yazılabilecek düz bilgiye çevirir.</summary>
    public static IlanFormu FormaCevir(Ilan i)
    {
        var f = new IlanFormu
        {
            Kategori = i.Kategori, Tur = i.Tur, Baslik = i.Baslik, Fiyat = i.Fiyat, MetreKare = i.MetreKare,
            Sehir = i.Sehir, Ilce = i.Ilce, Enlem = i.Enlem, Boylam = i.Boylam, Aciklama = i.Aciklama
        };
        switch (i)
        {
            case Konut k: (f.OdaSayisi, f.BinaYasi, f.Esyali) = (k.OdaSayisi, k.BinaYasi, k.Esyali); break;
            case Arsa a: f.Imarli = a.Imarli; break;
            case IsYeri y: f.KullanimAmaci = y.KullanimAmaci; break;
        }
        return f;
    }
}
