using Emlak.Core.Modeller;

namespace Emlak.Masaustu.Formlar;

/// <summary>İlan tablosundaki bir satır. Tablo bu düz bilgiyi gösterir, kaynağı ise <see cref="Ilan"/> nesnesidir.</summary>
public sealed class IlanSatiri(Ilan ilan)
{
    public Ilan Ilan { get; } = ilan;
    public int No => Ilan.Id;
    public string Baslik => Ilan.Baslik;
    public string Kategori => Ilan.Kategori;
    public string Tur => Ilan.Tur == IlanTuru.Satilik ? "Satılık" : "Kiralık";
    public string Sehir => Ilan.Sehir;
    public string Ilce => Ilan.Ilce;
    public decimal Fiyat => Ilan.Fiyat;
    public double MetreKare => Ilan.MetreKare;
    public decimal MetreKareFiyati => Ilan.MetreKareFiyati;
    public string Ozet => Ilan.Ozet;
    public decimal Komisyon => Ilan.KomisyonHesapla();   // çok biçimlilik: her ilan türü kendi hesabını yapar
    public int Fotograf => Ilan.Fotograflar.Count;
    public string Durum => Ilan.Durum == IlanDurumu.Yayinda ? "Yayında" : "Kapandı";
}
