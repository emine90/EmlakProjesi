using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Emlak.Masaustu.Asistan;

/// <summary>
/// Yapay zekâ pencerelerinin ortak iskeleti: altta durum satırı ve bekleme çubuğu,
/// istek sürerken düğmeler kapalı, pencere kapanınca istek iptal edilir.
/// Alt sınıflar isteklerini <see cref="Calistir"/> ile yapar; hata yakalama tek yerde.
/// </summary>
public abstract class YapayZekaFormu : XtraForm
{
    private readonly MarqueeProgressBarControl _bekleme = new() { Dock = DockStyle.Right, Width = 120, Visible = false };
    private readonly LabelControl _durum = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private CancellationTokenSource? _iptal;

    protected YapayZekaFormu(string baslik, Size boyut)
    {
        Text = baslik;
        Icon = Gorunum.Ikon();
        ClientSize = boyut;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(16);

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 32, BorderStyle = BorderStyles.NoBorder };
        _durum.Appearance.ForeColor = Gorunum.Soluk;
        _durum.Appearance.Options.UseForeColor = true;
        alt.Controls.AddRange([_durum, _bekleme]);
        Controls.Add(alt);
        Durum("Yapay zekâ (Google Gemini) ile üretilir; göndermeden ya da kullanmadan önce kontrol et.");
        FormClosing += (_, _) => _iptal?.Cancel();
    }

    /// <summary>Pencerenin ana içeriğini ekler (alttaki durum satırının üstünde kalan alanı doldurur).</summary>
    protected void Icerik(Control icerik)
    {
        icerik.Dock = DockStyle.Fill;
        Controls.Add(icerik);
        icerik.BringToFront();   // yerleşimde en son ele alınır, kalan alanı doldurur
    }

    protected void Durum(string mesaj, bool hata = false)
    {
        _durum.Text = mesaj;
        _durum.Appearance.ForeColor = hata ? Gorunum.Mercan : Gorunum.Soluk;
    }

    /// <summary>Bir yapay zekâ isteğini pencere donmadan (async/await) çalıştırır; sürerken verilen düğmeler kapalı kalır.</summary>
    protected async Task Calistir(Func<CancellationToken, Task> istek, params Control[] kapalilar)
    {
        _iptal?.Cancel();
        _iptal = new CancellationTokenSource();
        var iptal = _iptal.Token;
        foreach (var c in kapalilar) c.Enabled = false;
        _bekleme.Visible = true;
        UseWaitCursor = true;
        Durum("Yapay zekâ düşünüyor…");
        try
        {
            await istek(iptal);
            Durum("Yapay zekâ (Google Gemini) ile üretildi; kullanmadan önce kontrol et.");
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            // Pencere kapandı ya da yeni istek gönderildi; bir şey yapmaya gerek yok.
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            if (!IsDisposed) Durum(e.Message, hata: true);
        }
        finally
        {
            if (!IsDisposed)
            {
                foreach (var c in kapalilar) c.Enabled = true;
                _bekleme.Visible = false;
                UseWaitCursor = false;
            }
        }
    }

    protected static SimpleButton Dugme(string yazi, bool ana = false)
    {
        var d = new SimpleButton { Text = yazi, Size = new Size(ana ? 150 : 130, 36) };
        if (ana)
        {
            d.Appearance.BackColor = Gorunum.Mor;
            d.Appearance.ForeColor = Color.White;
            d.Appearance.Options.UseBackColor = d.Appearance.Options.UseForeColor = true;
        }
        return d;
    }

    protected static LabelControl Etiket(string yazi, float boyut = 10f, bool kalin = false, Color? renk = null)
    {
        var l = new LabelControl { Text = yazi, AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical, Dock = DockStyle.Top };
        l.Appearance.Font = new Font("Segoe UI", boyut, kalin ? FontStyle.Bold : FontStyle.Regular);
        l.Appearance.ForeColor = renk ?? Gorunum.Lacivert;
        l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = true;
        l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        return l;
    }
}
