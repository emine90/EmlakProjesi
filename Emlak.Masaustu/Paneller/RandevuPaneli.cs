using DevExpress.Data;
using DevExpress.Utils;
using Emlak.Core.Servisler;
using Emlak.Masaustu.Formlar;

namespace Emlak.Masaustu.Paneller;

/// <summary>Tüm randevular; yaklaşanlar üstte, geçmiş olanlar soluk.</summary>
public sealed class RandevuPaneli : TabloPaneli<RandevuSatiri>
{
    private readonly RandevuServisi _randevular;

    public RandevuPaneli(RandevuServisi randevular) : base("Randevularda ara (isim, telefon, ilan)...")
    {
        _randevular = randevular;

        var zaman = Kolon(nameof(RandevuSatiri.Zaman), "Tarih ve saat", 150, "dd.MM.yyyy  HH:mm", FormatType.DateTime);
        zaman.SortOrder = ColumnSortOrder.Ascending;
        Kolon(nameof(RandevuSatiri.IlanNo), "İlan No", 70);
        var ilan = Kolon(nameof(RandevuSatiri.Ilan), "İlan", 260);
        ilan.Summary.Add(SummaryItemType.Count, nameof(RandevuSatiri.Ilan), "{0} randevu");
        Kolon(nameof(RandevuSatiri.Sehir), "Şehir", 110);
        Kolon(nameof(RandevuSatiri.AdSoyad), "Ad soyad", 170);
        Kolon(nameof(RandevuSatiri.Telefon), "Telefon", 140);
        Kolon(nameof(RandevuSatiri.Durum), "Durum", 100);

        Izgara.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && Izgara.GetRow(e.RowHandle) is RandevuSatiri { Yaklasan: false })
                e.Appearance.ForeColor = Color.Gray;
        };
    }

    protected override IEnumerable<RandevuSatiri> Satirlar() => _randevular.Tumu.Select(r => new RandevuSatiri(r));

    protected override object Anahtar(RandevuSatiri satir) => (satir.IlanNo, satir.Zaman);
}
