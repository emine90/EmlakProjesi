using DevExpress.XtraEditors;
using Emlak.Core.YapayZeka;

namespace Emlak.Masaustu.Asistan;

/// <summary>Doğal dilde arama: danışman cümleyi yazar, yapay zekâ filtreye çevirir, tablo süzülür.</summary>
public sealed class AkilliAramaFormu : YapayZekaFormu
{
    private static readonly string[] Ornekler =
    [
        "Malatya'da 7 milyonun altında satılık müstakil ev",
        "İstanbul'da kiralık en az 2+1 daire",
        "Ankara'da satılık ofis ya da dükkân",
        "İmarlı arsa, 5 milyona kadar"
    ];

    private readonly AkilliArama _arama;
    private readonly MemoEdit _cumle = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _ara = Dugme("Yapay zekâ ile ara", ana: true), _vazgec = Dugme("Vazgeç");

    public AkilliAramaSonucu? Sonuc { get; private set; }

    public AkilliAramaFormu(AkilliArama arama) : base("Yapay zekâ ile ara", new Size(560, 380))
    {
        _arama = arama;
        _cumle.Properties.MaxLength = 300;
        _cumle.Properties.NullValuePrompt = "Örnek: Malatya'da 3 milyonun altında bahçeli ev";

        var duzen = new TableLayoutPanel { ColumnCount = 1, Padding = new Padding(0) };
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        duzen.Controls.Add(Etiket("Ne aradığını kendi cümlenle yaz; yapay zekâ cümleyi şehir, kategori, fiyat ve oda filtrelerine çevirsin.", 10f), 0, 0);
        duzen.Controls.Add(_cumle, 0, 1);
        duzen.Controls.Add(Etiket("Örnekler (tıklayınca kutuya yazılır):", 9.5f, renk: Gorunum.Soluk), 0, 2);

        var ornekler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        foreach (var o in Ornekler)
        {
            var bag = new HyperlinkLabelControl { Text = o, Margin = new Padding(0, 2, 0, 2) };
            bag.Click += (_, _) => _cumle.Text = o;
            ornekler.Controls.Add(bag);
        }
        duzen.Controls.Add(ornekler, 0, 3);

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        dugmeler.Controls.AddRange([_ara, _vazgec]);
        duzen.Controls.Add(dugmeler, 0, 4);
        Icerik(duzen);

        _vazgec.DialogResult = DialogResult.Cancel;
        CancelButton = _vazgec;
        _ara.Click += async (_, _) => await Calistir(async iptal =>
        {
            Sonuc = await _arama.CalistirAsync(_cumle.Text, iptal);
            DialogResult = DialogResult.OK;
        }, _ara, _cumle);
    }
}
