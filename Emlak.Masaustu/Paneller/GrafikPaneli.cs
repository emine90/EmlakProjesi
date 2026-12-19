using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Masaustu.Paneller;

/// <summary>Özet sayılar ve DevExpress ChartControl grafikleri: kategori, şehir ve m² fiyatı dağılımı.</summary>
public sealed class GrafikPaneli : XtraUserControl
{
    private readonly IlanServisi _ilanlar;
    private readonly RandevuServisi _randevular;
    private readonly LabelControl _toplam = Kutu(), _yayinda = Kutu(), _ortalama = Kutu(), _randevu = Kutu();
    private readonly ChartControl _kategori, _sehir, _metreKare;

    public GrafikPaneli(IlanServisi ilanlar, RandevuServisi randevular)
    {
        _ilanlar = ilanlar;
        _randevular = randevular;
        Padding = new Padding(12);

        _kategori = Grafik("Kategoriye göre ilanlar", ViewType.Doughnut);
        _sehir = Grafik("Şehre göre ilan sayısı (ilk 8)", ViewType.Bar);
        _metreKare = Grafik("Şehre göre ortalama m² fiyatı (TL)", ViewType.Bar);

        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
        for (int i = 0; i < 4; i++) ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        ust.Controls.AddRange([_toplam, _yayinda, _ortalama, _randevu]);

        var izgara = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        izgara.Controls.Add(ust, 0, 0);
        izgara.SetColumnSpan(ust, 2);
        izgara.Controls.Add(_kategori, 0, 1);
        izgara.Controls.Add(_sehir, 1, 1);
        izgara.Controls.Add(_metreKare, 0, 2);
        izgara.SetColumnSpan(_metreKare, 2);
        Controls.Add(izgara);
    }

    public void Yenile()
    {
        var yayinda = _ilanlar.Tumu.Where(i => i.Durum == IlanDurumu.Yayinda).ToList();
        _toplam.Text = Metin("Toplam ilan", _ilanlar.Tumu.Count.ToString("N0"));
        _yayinda.Text = Metin("Yayında", yayinda.Count.ToString("N0"));
        _ortalama.Text = Metin("Ortalama fiyat", yayinda.Count == 0 ? "—" : $"{yayinda.Average(i => i.Fiyat):N0} TL");
        _randevu.Text = Metin("Yaklaşan randevu", _randevular.Tumu.Count(r => r.Zaman > DateTime.Now).ToString("N0"));

        Doldur(_kategori, yayinda.GroupBy(i => i.Kategori).Select(g => (g.Key, (double)g.Count())));
        Doldur(_sehir, yayinda.GroupBy(i => i.Sehir).OrderByDescending(g => g.Count()).Take(8)
            .Select(g => (g.Key, (double)g.Count())));
        Doldur(_metreKare, yayinda.Where(i => i.MetreKare > 0).GroupBy(i => i.Sehir)
            .Select(g => (g.Key, (double)g.Average(i => i.MetreKareFiyati))).OrderByDescending(n => n.Item2));
    }

    private static void Doldur(ChartControl grafik, IEnumerable<(string Ad, double Deger)> noktalar)
    {
        var seri = grafik.Series[0];
        seri.Points.BeginUpdate();
        seri.Points.Clear();
        foreach (var (ad, deger) in noktalar) seri.Points.Add(new SeriesPoint(ad, Math.Round(deger)));
        seri.Points.EndUpdate();
    }

    private static ChartControl Grafik(string baslik, ViewType tur)
    {
        var grafik = new ChartControl { Dock = DockStyle.Fill, Margin = new Padding(6) };
        var palet = new Palette("Anahtar");
        foreach (var renk in new[] { Gorunum.Mor, Gorunum.Mercan, Gorunum.Amber, Gorunum.Lacivert, Gorunum.Soluk })
            palet.Add(new PaletteEntry(renk));
        grafik.PaletteRepository.Add(palet.Name, palet);
        grafik.PaletteName = palet.Name;
        grafik.Titles.Add(new ChartTitle { Text = baslik, Font = new Font("Segoe UI", 11f, FontStyle.Bold), TextColor = Gorunum.Lacivert });

        var seri = new Series(baslik, tur);
        seri.LabelsVisibility = DefaultBoolean.True;
        if (tur == ViewType.Doughnut)
        {
            seri.Label.TextPattern = "{A}: {V} ({VP:P0})";
            grafik.Legend.Visibility = DefaultBoolean.True;
        }
        else
        {
            seri.Label.TextPattern = "{V:N0}";
            ((SideBySideBarSeriesView)seri.View).Color = Gorunum.Mor;
            grafik.Legend.Visibility = DefaultBoolean.False;
        }
        grafik.Series.Add(seri);
        return grafik;
    }

    private static LabelControl Kutu()
    {
        var l = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            AllowHtmlString = true,
            Margin = new Padding(6),
            Padding = new Padding(16, 8, 8, 8)
        };
        l.Appearance.BackColor = Color.FromArgb(244, 243, 255);
        l.Appearance.Font = new Font("Segoe UI", 10f);
        l.Appearance.ForeColor = Gorunum.Soluk;
        l.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        l.Appearance.Options.UseBackColor = l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = true;
        return l;
    }

    private static string Metin(string baslik, string deger) =>
        $"{baslik}<br><size=+8><b><color=#17133F>{deger}</color></b></size>";
}
