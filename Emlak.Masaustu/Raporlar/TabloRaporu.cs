using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;

namespace Emlak.Masaustu.Raporlar;

/// <summary>
/// DevExpress XtraReports ile kodla kurulan ortak rapor iskeleti: logo ve başlık, sütun başlıkları,
/// isteğe bağlı gruplama, satırlar ve sayfa numarası.
/// Alt sınıflar yalnızca sütunları, gruplamayı ve özet cümlesini tanımlar
/// (soyut sınıf + generic + çok biçimlilik: her rapor kendi sütunlarını söyler).
/// </summary>
public abstract class TabloRaporu<T> : XtraReport
{
    /// <summary>Rapordaki bir sütun. <paramref name="Oran"/> sütunun göreli genişliğidir.</summary>
    protected sealed record Sutun(string Alan, string Baslik, float Oran, string? Bicim = null, bool Sayi = false);

    protected abstract string RaporBasligi { get; }
    protected abstract IReadOnlyList<Sutun> Sutunlar { get; }
    protected abstract string Ozet(IReadOnlyList<T> satirlar);

    /// <summary>Doluysa satırlar bu alana göre gruplanır (ör. şehir).</summary>
    protected virtual string? GrupAlani => null;
    protected virtual string GrupBasligi => "";

    private static readonly Color CiftSatirRengi = Color.FromArgb(244, 243, 255);
    private static readonly Color CizgiRengi = Color.FromArgb(225, 223, 240);

    /// <summary>Raporu verilen satırlarla kurar. Zincirleme kullanım için raporun kendisini döndürür.</summary>
    public TabloRaporu<T> Hazirla(IReadOnlyList<T> satirlar, string hazirlayan)
    {
        Bands.Clear();
        StyleSheet.Clear();
        Landscape = true;
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(40, 40, 40, 40);
        Font = new DXFont("Segoe UI", 9f);
        DisplayName = RaporBasligi;   // PDF kaydederken önerilen dosya adı
        DataSource = satirlar;

        float genislik = PageWidth - Margins.Left - Margins.Right;
        StyleSheet.Add(new XRControlStyle { Name = "CiftSatir", BackColor = CiftSatirRengi });

        Bands.Add(new TopMarginBand { HeightF = 40 });
        Bands.Add(UstBilgi(satirlar, hazirlayan, genislik));
        Bands.Add(new PageHeaderBand { HeightF = 28, Controls = { Tablo(genislik, 28, BaslikHucresi) } });
        if (GrupAlani is { } alan) GrupBantlariniEkle(alan, genislik);
        Bands.Add(new DetailBand { HeightF = 24, Controls = { Tablo(genislik, 24, VeriHucresi, ciftSatirStili: true) } });
        Bands.Add(new BottomMarginBand { HeightF = 40, Controls = { SayfaNumarasi(genislik) } });
        return this;
    }

    private ReportHeaderBand UstBilgi(IReadOnlyList<T> satirlar, string hazirlayan, float genislik)
    {
        var bant = new ReportHeaderBand { HeightF = 100 };
        bant.Controls.Add(new XRPictureBox
        {
            BoundsF = new RectangleF(0, 0, 56, 56),
            Sizing = ImageSizeMode.ZoomImage,
            ImageSource = new ImageSource(Gorunum.Logo())
        });
        bant.Controls.Add(new XRLabel
        {
            Text = RaporBasligi,
            BoundsF = new RectangleF(68, 2, genislik - 68, 32),
            Font = new DXFont("Segoe UI", 18f, DXFontStyle.Bold),
            ForeColor = Gorunum.Lacivert
        });
        bant.Controls.Add(new XRLabel
        {
            Text = $"Anahtar Emlak  ·  {DateTime.Now:dd.MM.yyyy HH:mm}  ·  Hazırlayan: {hazirlayan}",
            BoundsF = new RectangleF(68, 36, genislik - 68, 20),
            ForeColor = Gorunum.Soluk
        });
        bant.Controls.Add(new XRLabel
        {
            Text = Ozet(satirlar),
            BoundsF = new RectangleF(0, 66, genislik, 24),
            Font = new DXFont("Segoe UI", 10f, DXFontStyle.Bold),
            ForeColor = Gorunum.Mor
        });
        return bant;
    }

    private void GrupBantlariniEkle(string alan, float genislik)
    {
        var ust = new GroupHeaderBand { HeightF = 32 };
        ust.GroupFields.Add(new GroupField(alan));
        var baslik = new XRLabel
        {
            BoundsF = new RectangleF(0, 6, genislik, 24),
            Font = new DXFont("Segoe UI", 11f, DXFontStyle.Bold),
            ForeColor = Gorunum.Lacivert
        };
        baslik.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"'{GrupBasligi}: ' + [{alan}]"));
        ust.Controls.Add(baslik);
        Bands.Add(ust);

        var alt = new GroupFooterBand { HeightF = 26 };
        var sayac = new XRLabel
        {
            BoundsF = new RectangleF(0, 2, genislik, 20),
            TextAlignment = TextAlignment.MiddleRight,
            ForeColor = Gorunum.Soluk,
            TextFormatString = "{0} kayıt",
            Summary = new XRSummary { Running = SummaryRunning.Group }
        };
        sayac.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"sumCount([{alan}])"));
        alt.Controls.Add(sayac);
        Bands.Add(alt);
    }

    // Tüm sütunlar tek satırlık bir tabloda, göreli genişlikleriyle yan yana durur.
    private XRTable Tablo(float genislik, float yukseklik, Func<Sutun, XRTableCell> hucreYap, bool ciftSatirStili = false)
    {
        var tablo = new XRTable { BoundsF = new RectangleF(0, 0, genislik, yukseklik) };
        tablo.BeginInit();
        var satir = new XRTableRow { Weight = 1 };
        if (ciftSatirStili) satir.EvenStyleName = "CiftSatir";
        foreach (var s in Sutunlar)
        {
            var hucre = hucreYap(s);
            hucre.Weight = s.Oran;
            hucre.Padding = new PaddingInfo(6, 6, 0, 0);
            hucre.TextAlignment = s.Sayi ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft;
            hucre.WordWrap = false;
            satir.Cells.Add(hucre);
        }
        tablo.Rows.Add(satir);
        tablo.EndInit();
        return tablo;
    }

    private static XRTableCell BaslikHucresi(Sutun s) => new()
    {
        Text = s.Baslik,
        BackColor = Gorunum.Lacivert,
        ForeColor = Color.White,
        Font = new DXFont("Segoe UI", 9f, DXFontStyle.Bold)
    };

    private static XRTableCell VeriHucresi(Sutun s)
    {
        var hucre = new XRTableCell
        {
            Borders = BorderSide.Bottom,
            BorderColor = CizgiRengi,
            TextFormatString = s.Bicim is null ? null : $"{{0:{s.Bicim}}}"
        };
        hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"[{s.Alan}]"));
        return hucre;
    }

    private static XRPageInfo SayfaNumarasi(float genislik) => new()
    {
        BoundsF = new RectangleF(0, 10, genislik, 20),
        PageInfo = PageInfo.NumberOfTotal,
        TextFormatString = "Sayfa {0} / {1}",
        TextAlignment = TextAlignment.MiddleRight,
        ForeColor = Gorunum.Soluk
    };
}
