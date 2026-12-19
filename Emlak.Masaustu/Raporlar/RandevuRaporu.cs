using Emlak.Masaustu.Formlar;

namespace Emlak.Masaustu.Raporlar;

/// <summary>Randevuların güne göre gruplanmış listesi.</summary>
public sealed class RandevuRaporu : TabloRaporu<RandevuSatiri>
{
    protected override string RaporBasligi => "Randevu Raporu";
    protected override string? GrupAlani => nameof(RandevuSatiri.Gun);
    protected override string GrupBasligi => "Gün";

    protected override IReadOnlyList<Sutun> Sutunlar { get; } =
    [
        new(nameof(RandevuSatiri.Saat), "Saat", 0.6f),
        new(nameof(RandevuSatiri.IlanNo), "İlan No", 0.6f, Sayi: true),
        new(nameof(RandevuSatiri.Ilan), "İlan", 2.6f),
        new(nameof(RandevuSatiri.Sehir), "Şehir", 1f),
        new(nameof(RandevuSatiri.AdSoyad), "Ad soyad", 1.6f),
        new(nameof(RandevuSatiri.Telefon), "Telefon", 1.2f),
        new(nameof(RandevuSatiri.Durum), "Durum", 0.9f)
    ];

    protected override string Ozet(IReadOnlyList<RandevuSatiri> satirlar) => satirlar.Count == 0
        ? "Raporlanacak randevu yok."
        : $"{satirlar.Count} randevu  ·  {satirlar.Count(s => s.Yaklasan)} yaklaşan  ·  {satirlar.Count(s => !s.Yaklasan)} geçmiş";
}
