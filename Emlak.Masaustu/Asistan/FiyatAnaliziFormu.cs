using System.Globalization;
using DevExpress.XtraEditors;
using Emlak.Core.Modeller;
using Emlak.Core.YapayZeka;

namespace Emlak.Masaustu.Asistan;

/// <summary>
/// Seçili ilanın m² fiyatını benzer ilanlarla karşılaştırır. Sayılar hemen (bizim hesabımızla) görünür,
/// yapay zekânın yorumu ardından gelir.
/// </summary>
public sealed class FiyatAnaliziFormu : YapayZekaFormu
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private readonly FiyatYorumcusu _yorumcu;
    private readonly FiyatSorusu _soru;
    private readonly MemoEdit _yorum = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _yenile = Dugme("Yeniden yorumla"), _kapat = Dugme("Kapat", ana: true);

    public FiyatAnaliziFormu(FiyatYorumcusu yorumcu, Ilan ilan, IEnumerable<Ilan> tumu)
        : base($"Fiyat analizi — No {ilan.Id}", new Size(600, 520))
    {
        _yorumcu = yorumcu;
        var piyasa = PiyasaKarsilastirmasi.Hesapla(ilan, tumu);
        _soru = new FiyatSorusu(ilan, piyasa);
        _yorum.Properties.ReadOnly = true;
        _yorum.Properties.WordWrap = true;
        _yorum.Properties.ScrollBars = ScrollBars.Vertical;
        _yorum.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

        var renk = piyasa.Seviye switch
        {
            FiyatSeviyesi.Uygun => Color.SeaGreen,
            FiyatSeviyesi.Yuksek => Gorunum.Mercan,
            _ => Gorunum.Mor
        };

        var duzen = new TableLayoutPanel { ColumnCount = 1 };
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        duzen.Controls.Add(Etiket($"{ilan.Baslik}  ·  {ilan.Ilce} / {ilan.Sehir}", 12f, kalin: true), 0, 0);
        duzen.Controls.Add(Etiket(piyasa.SeviyeYazisi + (piyasa.BenzerSayisi > 0 ? $"  ({Isaret(piyasa.FarkYuzde)})" : ""), 14f, kalin: true, renk), 0, 1);
        duzen.Controls.Add(Etiket(Sayilar(piyasa), 10f, renk: Gorunum.Soluk), 0, 2);
        duzen.Controls.Add(Etiket("Yapay zekânın yorumu:", 10f, kalin: true), 0, 3);
        duzen.Controls.Add(_yorum, 0, 4);
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        dugmeler.Controls.AddRange([_kapat, _yenile]);
        duzen.Controls.Add(dugmeler, 0, 5);
        Icerik(duzen);

        _kapat.DialogResult = DialogResult.OK;
        AcceptButton = CancelButton = _kapat;
        _yenile.Click += async (_, _) => await Yorumla();
        Shown += async (_, _) => await Yorumla();
    }

    private Task Yorumla()
    {
        if (!_yorumcu.Hazir)
        {
            _yorum.Text = _yorumcu.HazirDegilMesaji;
            _yenile.Enabled = false;
            return Task.CompletedTask;
        }
        return Calistir(async iptal => _yorum.Text = (await _yorumcu.CalistirAsync(_soru, iptal)).Yorum, _yenile);
    }

    private static string Sayilar(PiyasaKarsilastirmasi p) => p.BenzerSayisi == 0
        ? $"Bu ilanın m² fiyatı {p.IlanMetreKareFiyati.ToString("N0", Tr)} TL. Aynı kategori ve türde karşılaştırılacak başka yayında ilan yok."
        : $"Bu ilan: {p.IlanMetreKareFiyati.ToString("N0", Tr)} TL/m²   ·   Benzerlerin ortalaması: {p.OrtalamaMetreKareFiyati.ToString("N0", Tr)} TL/m²\n" +
          $"Kapsam: {p.Kapsam}, {p.BenzerSayisi} benzer ilan (en düşük {p.EnDusuk.ToString("N0", Tr)}, en yüksek {p.EnYuksek.ToString("N0", Tr)} TL/m²)";

    private static string Isaret(decimal yuzde) => (yuzde > 0 ? "+" : "") + "%" + yuzde.ToString("0.#", Tr);
}
