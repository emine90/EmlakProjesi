using DevExpress.XtraEditors;
using Emlak.Core.Modeller;
using Emlak.Core.YapayZeka;

namespace Emlak.Masaustu.Asistan;

/// <summary>Randevu için müşteriye gönderilecek hatırlatma mesajı. Mesaj gönderilmez; danışman kopyalayıp kendisi gönderir.</summary>
public sealed class MusteriMesajiFormu : YapayZekaFormu
{
    private readonly MusteriMesajYazari _yazar;
    private readonly Randevu _randevu;
    private readonly MemoEdit _mesaj = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _uzunluk;
    private readonly SimpleButton _kopyala = Dugme("Kopyala", ana: true), _yeniden = Dugme("Yeniden yaz"), _kapat = Dugme("Kapat");

    public MusteriMesajiFormu(MusteriMesajYazari yazar, Randevu randevu)
        : base($"Müşteriye mesaj — {randevu.AdSoyad}", new Size(540, 400))
    {
        _yazar = yazar;
        _randevu = randevu;
        _mesaj.Properties.MaxLength = MusteriMesajYazari.EnUzunMesaj;
        _mesaj.Properties.WordWrap = true;
        _mesaj.Properties.Appearance.Font = new Font("Segoe UI", 11f);
        _uzunluk = Etiket("", 9f, renk: Gorunum.Soluk);
        _mesaj.EditValueChanged += (_, _) => _uzunluk.Text = $"{_mesaj.Text.Length} / {MusteriMesajYazari.EnUzunMesaj} karakter · düzenleyebilirsin";

        var duzen = new TableLayoutPanel { ColumnCount = 1 };
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        duzen.Controls.Add(Etiket($"{randevu.Zaman:dd.MM.yyyy HH:mm}  ·  {randevu.IlanBasligi}  ·  {randevu.Telefon}", 10f, kalin: true), 0, 0);
        duzen.Controls.Add(_mesaj, 0, 1);
        duzen.Controls.Add(_uzunluk, 0, 2);
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        dugmeler.Controls.AddRange([_kapat, _kopyala, _yeniden]);
        duzen.Controls.Add(dugmeler, 0, 3);
        Icerik(duzen);

        _kapat.DialogResult = DialogResult.Cancel;
        CancelButton = _kapat;
        _kopyala.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_mesaj.Text)) return;
            Clipboard.SetText(_mesaj.Text);
            Durum("Mesaj panoya kopyalandı; WhatsApp ya da SMS'e yapıştırabilirsin.");
        };
        _yeniden.Click += async (_, _) => await Yaz();
        Shown += async (_, _) => await Yaz();
    }

    private Task Yaz()
    {
        if (!_yazar.Hazir)
        {
            Durum(_yazar.HazirDegilMesaji, hata: true);
            _yeniden.Enabled = false;
            return Task.CompletedTask;
        }
        return Calistir(async iptal => _mesaj.Text = await _yazar.CalistirAsync(_randevu, iptal), _yeniden, _kopyala);
    }
}
