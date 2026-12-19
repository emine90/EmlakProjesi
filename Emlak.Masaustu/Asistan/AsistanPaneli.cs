using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Emlak.Core.Servisler;
using Emlak.Core.YapayZeka;

namespace Emlak.Masaustu.Asistan;

/// <summary>
/// Yapay zekâ portföy asistanı: ofisin ilan ve randevu verileri hakkında Türkçe soru-cevap.
/// Cevaplar yalnızca bizim verilerimize dayanır; müşterilerin adı ve telefonu modele gönderilmez.
/// </summary>
public sealed class AsistanPaneli : XtraUserControl
{
    private readonly PortfoyAsistani _asistan;
    private readonly IlanServisi _ilanlar;
    private readonly RandevuServisi _randevular;
    private readonly MemoEdit _sohbet = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _soru = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _sor = new() { Text = "Sor", Dock = DockStyle.Right, Width = 110 };
    private readonly MarqueeProgressBarControl _bekleme = new() { Dock = DockStyle.Bottom, Height = 6, Visible = false };
    private readonly List<SimpleButton> _hazirDugmeler = [];
    private CancellationTokenSource? _iptal;

    public AsistanPaneli(PortfoyAsistani asistan, IlanServisi ilanlar, RandevuServisi randevular)
    {
        _asistan = asistan;
        _ilanlar = ilanlar;
        _randevular = randevular;
        Padding = new Padding(16);

        _sohbet.Properties.ReadOnly = true;
        _sohbet.Properties.WordWrap = true;
        _sohbet.Properties.ScrollBars = ScrollBars.Vertical;
        _sohbet.Properties.Appearance.Font = new Font("Segoe UI", 11f);
        _sohbet.Text = asistan.Hazir
            ? "Ofisin ilanları ve randevuları hakkında soru sor. Cevaplar yalnızca bu uygulamadaki verilere dayanır; " +
              "müşterilerin adı ve telefonu yapay zekâya gönderilmez.\r\n\r\nSağdaki hazır sorulardan birine tıklayarak başlayabilirsin."
            : asistan.HazirDegilMesaji;

        _soru.Properties.MaxLength = 500;
        _soru.Properties.NullValuePrompt = "Sorunu yaz ve Enter'a bas (ör. Malatya'daki ilanların ortalama m² fiyatı ne?)";
        _soru.Properties.Appearance.Font = new Font("Segoe UI", 11f);
        _sor.Appearance.BackColor = Gorunum.Mor;
        _sor.Appearance.ForeColor = Color.White;
        _sor.Appearance.Options.UseBackColor = _sor.Appearance.Options.UseForeColor = true;

        var giris = new PanelControl { Dock = DockStyle.Bottom, Height = 44, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 8, 0, 0) };
        giris.Controls.AddRange([_soru, _sor]);
        _soru.BringToFront();

        var hazir = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 300, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16, 0, 0, 0) };
        var baslik = new LabelControl { Text = "Hazır sorular", Margin = new Padding(0, 0, 0, 8) };
        baslik.Appearance.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        baslik.Appearance.ForeColor = Gorunum.Lacivert;
        baslik.Appearance.Options.UseFont = baslik.Appearance.Options.UseForeColor = true;
        hazir.Controls.Add(baslik);
        foreach (var s in PortfoyAsistani.HazirSorular)
        {
            var d = new SimpleButton { Text = s, Width = 280, Height = 52, Margin = new Padding(0, 0, 0, 8) };
            d.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            d.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            d.Click += async (_, _) => await Sor(s);
            _hazirDugmeler.Add(d);
            hazir.Controls.Add(d);
        }

        Controls.Add(_sohbet);
        Controls.Add(_bekleme);
        Controls.Add(giris);
        Controls.Add(hazir);
        _sohbet.BringToFront();   // kalan alanı sohbet doldurur

        _sor.Click += async (_, _) => await Sor(_soru.Text);
        _soru.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await Sor(_soru.Text);
        };
        if (!asistan.Hazir)
        {
            _sor.Enabled = _soru.Enabled = false;
            foreach (var d in _hazirDugmeler) d.Enabled = false;
        }
    }

    private async Task Sor(string soru)
    {
        if (string.IsNullOrWhiteSpace(soru)) return;
        _iptal?.Cancel();
        _iptal = new CancellationTokenSource();
        Ekle($"Sen: {soru.Trim()}");
        _soru.Text = "";
        Kilitle(true);
        try
        {
            var cevap = await _asistan.CalistirAsync(new PortfoySorusu(soru, _ilanlar.Tumu, _randevular.Tumu), _iptal.Token);
            Ekle($"Asistan: {cevap}");
        }
        catch (OperationCanceledException) { }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            Ekle($"Asistan: (cevap alınamadı) {e.Message}");
        }
        finally
        {
            if (!IsDisposed) Kilitle(false);
        }
    }

    private void Ekle(string satir)
    {
        _sohbet.Text = (_sohbet.Text + "\r\n\r\n" + satir.Replace("\r\n", "\n").Replace("\n", "\r\n")).Trim();
        _sohbet.SelectionStart = _sohbet.Text.Length;
        _sohbet.ScrollToCaret();
    }

    private void Kilitle(bool bekliyor)
    {
        _bekleme.Visible = bekliyor;
        _sor.Enabled = _soru.Enabled = !bekliyor;
        foreach (var d in _hazirDugmeler) d.Enabled = !bekliyor;
        if (!bekliyor) _soru.Focus();
    }
}
