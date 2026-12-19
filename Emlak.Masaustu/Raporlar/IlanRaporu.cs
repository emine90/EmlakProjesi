using Emlak.Masaustu.Formlar;

namespace Emlak.Masaustu.Raporlar;

/// <summary>İlanların şehre göre gruplanmış listesi; fiyat, m² fiyatı ve komisyonla birlikte.</summary>
public sealed class IlanRaporu : TabloRaporu<IlanSatiri>
{
    protected override string RaporBasligi => "İlan Raporu";
    protected override string? GrupAlani => nameof(IlanSatiri.Sehir);
    protected override string GrupBasligi => "Şehir";

    protected override IReadOnlyList<Sutun> Sutunlar { get; } =
    [
        new(nameof(IlanSatiri.No), "No", 0.5f, Sayi: true),
        new(nameof(IlanSatiri.Baslik), "Başlık", 3f),
        new(nameof(IlanSatiri.Kategori), "Kategori", 1f),
        new(nameof(IlanSatiri.Tur), "Durum", 0.9f),
        new(nameof(IlanSatiri.Ilce), "İlçe", 1.2f),
        new(nameof(IlanSatiri.Fiyat), "Fiyat (TL)", 1.3f, "N0", Sayi: true),
        new(nameof(IlanSatiri.MetreKare), "m²", 0.7f, "N0", Sayi: true),
        new(nameof(IlanSatiri.MetreKareFiyati), "m² fiyatı", 1f, "N0", Sayi: true),
        new(nameof(IlanSatiri.Komisyon), "Komisyon (TL)", 1.2f, "N0", Sayi: true),
        new(nameof(IlanSatiri.Durum), "Yayın", 0.9f)
    ];

    protected override string Ozet(IReadOnlyList<IlanSatiri> satirlar) => satirlar.Count == 0
        ? "Raporlanacak ilan yok."
        : $"{satirlar.Count} ilan  ·  ortalama fiyat {satirlar.Average(s => s.Fiyat):N0} TL  ·  " +
          $"toplam komisyon {satirlar.Sum(s => s.Komisyon):N0} TL  ·  {satirlar.Select(s => s.Sehir).Distinct().Count()} şehir";
}
