using Android.Content;
using Android.OS;
using Android.Content.PM;
using Android.Graphics;
using Android.Runtime;
using Android.Text;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using AUri = Android.Net.Uri;

namespace Emlak.Mobil;

// Anahtar Emlak'ın Android uygulaması: bilgisayarda çalışan siteyi tam ekran gösterir.
[Activity(Label = "Anahtar Emlak", MainLauncher = true, Icon = "@mipmap/ic_launcher",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
public class MainActivity : Activity
{
    private const int DosyaIstegi = 7;
    private const string AdresAnahtari = "sunucu";
    private static readonly Color Lacivert = Color.ParseColor("#17133F");

    private WebView? web;
    private IValueCallback? dosyaBekleyen;
    private ISharedPreferences ayarlar = null!;

    internal string? SunucuHost { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window?.SetStatusBarColor(Lacivert);
        Window?.SetNavigationBarColor(Lacivert);
        ayarlar = GetSharedPreferences("anahtar", FileCreationMode.Private)!;

        var adres = ayarlar.GetString(AdresAnahtari, null);
        if (string.IsNullOrEmpty(adres)) AdresSor(null);
        else SiteyiAc(adres);
    }

    // ---------- Bağlantı ekranı ----------
    internal void AdresSor(string? hata)
    {
        Kapat();
        var kutu = new LinearLayout(this) { Orientation = Orientation.Vertical };
        kutu.SetBackgroundColor(Lacivert);
        kutu.SetGravity(GravityFlags.CenterHorizontal);
        kutu.SetPadding(Dp(28), Dp(72), Dp(28), Dp(28));
        kutu.SetFitsSystemWindows(true);

        var logo = new ImageView(this);
        logo.SetImageResource(Resource.Mipmap.ic_launcher);
        kutu.AddView(logo, new LinearLayout.LayoutParams(Dp(96), Dp(96)));

        kutu.AddView(Yazi("Anahtar Emlak", 28, Color.White, kalin: true), Satir(18));
        kutu.AddView(Yazi("Bilgisayarda siteyi Visual Studio'da \"Telefon (Wi-Fi)\" ile başlat. " +
                          "Sonra bilgisayarın IP adresini yaz.", 15, Color.ParseColor("#C9C6E6")), Satir(8));

        var giris = new EditText(this)
        {
            Hint = "Örnek: 192.168.1.35",
            InputType = InputTypes.ClassText | InputTypes.TextVariationUri,
            Text = ayarlar.GetString(AdresAnahtari, null)
        };
        giris.SetSingleLine(true);
        giris.SetTextColor(Color.White);
        giris.SetHintTextColor(Color.ParseColor("#8C88B5"));
        kutu.AddView(giris, Satir(28));

        var hataYazisi = Yazi(hata ?? "", 14, Color.ParseColor("#FF8A5B"));
        kutu.AddView(hataYazisi, Satir(6));

        var dugme = new Button(this) { Text = "Bağlan" };
        dugme.SetTextColor(Lacivert);
        dugme.SetBackgroundColor(Color.ParseColor("#FFC978"));
        dugme.Click += (_, _) =>
        {
            var adres = AdresDuzelt(giris.Text);
            if (adres is null)
            {
                hataYazisi.Text = "Adres anlaşılamadı. Örnek: 192.168.1.35";
                return;
            }
            ayarlar.Edit()!.PutString(AdresAnahtari, adres)!.Apply();
            SiteyiAc(adres);
        };
        kutu.AddView(dugme, Satir(16, Dp(52)));

        SetContentView(kutu);
    }

    /// <summary>"192.168.1.35" gibi yazılanı "http://192.168.1.35:5210/" yapar.</summary>
    private static string? AdresDuzelt(string? yazilan)
    {
        var s = yazilan?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            s = "http://" + s;
        if (!System.Uri.TryCreate(s, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host)) return null;
        var kurucu = new UriBuilder(uri) { Path = "/" };
        if (uri.IsDefaultPort) kurucu.Port = 5210;
        return kurucu.Uri.ToString();
    }

    // ---------- Site ----------
    private void SiteyiAc(string adres)
    {
        Kapat();
        SunucuHost = AUri.Parse(adres)?.Host;

        web = new WebView(this);
        web.SetBackgroundColor(Lacivert);
        web.Settings.JavaScriptEnabled = true;    // Blazor ve DevExpress için gerekli
        web.Settings.DomStorageEnabled = true;    // oturum bilgisi tarayıcı deposunda tutuluyor
        web.SetWebViewClient(new SayfaIstemcisi(this));
        web.SetWebChromeClient(new DosyaIstemcisi(this));

        var cerceve = new FrameLayout(this);
        cerceve.SetBackgroundColor(Lacivert);
        cerceve.SetFitsSystemWindows(true);       // durum çubuğunun altına taşmasın
        cerceve.AddView(web, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        SetContentView(cerceve);

        web.LoadUrl(adres);
    }

    private void Kapat()
    {
        if (web is null) return;
        web.StopLoading();
        web.Destroy();
        web = null;
    }

    public override void OnBackPressed()
    {
        if (web?.CanGoBack() == true) web.GoBack();
        else if (web is not null) AdresSor(null);   // ilk sayfadayken geri: bağlantı ekranı
#pragma warning disable CA1422
        else base.OnBackPressed();
#pragma warning restore CA1422
    }

    // ---------- Fotoğraf seçme (ilan eklerken) ----------
    internal bool DosyaSec(IValueCallback? geriDonus)
    {
        dosyaBekleyen?.OnReceiveValue(null);
        dosyaBekleyen = geriDonus;

        var niyet = new Intent(Intent.ActionGetContent);
        niyet.AddCategory(Intent.CategoryOpenable);
        niyet.SetType("image/*");
        niyet.PutExtra(Intent.ExtraAllowMultiple, true);
        try
        {
            StartActivityForResult(Intent.CreateChooser(niyet, "Fotoğraf seç"), DosyaIstegi);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            dosyaBekleyen = null;
            return false;
        }
    }

    protected override void OnActivityResult(int requestCode, [GeneratedEnum] Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != DosyaIstegi || dosyaBekleyen is null) return;

        var secilenler = new List<AUri>();
        if (resultCode == Result.Ok && data is not null)
        {
            if (data.ClipData is { } klip)
            {
                for (int i = 0; i < klip.ItemCount; i++)
                    if (klip.GetItemAt(i)?.Uri is { } u) secilenler.Add(u);
            }
            else if (data.Data is { } tek)
            {
                secilenler.Add(tek);
            }
        }

        dosyaBekleyen.OnReceiveValue(secilenler.Count == 0 ? null
            : new Java.Lang.Object(JNIEnv.NewArray(secilenler.ToArray()), JniHandleOwnership.TransferLocalRef));
        dosyaBekleyen = null;
    }

    // ---------- Yardımcılar ----------
    private int Dp(int deger) => (int)(deger * Resources!.DisplayMetrics!.Density);

    private LinearLayout.LayoutParams Satir(int ustBosluk, int yukseklik = ViewGroup.LayoutParams.WrapContent)
    {
        var p = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, yukseklik);
        p.TopMargin = Dp(ustBosluk);
        return p;
    }

    private TextView Yazi(string metin, float boyut, Color renk, bool kalin = false)
    {
        var t = new TextView(this) { Text = metin, TextSize = boyut, Gravity = GravityFlags.Center };
        t.SetTextColor(renk);
        if (kalin) t.SetTypeface(null, TypefaceStyle.Bold);
        return t;
    }
}

internal class SayfaIstemcisi(MainActivity ana) : WebViewClient
{
    public override void OnReceivedError(WebView? view, IWebResourceRequest? request, WebResourceError? error)
    {
        if (request?.IsForMainFrame == true)
            ana.AdresSor("Siteye ulaşılamadı. Bilgisayarda site açık mı, telefon aynı Wi-Fi'da mı?");
    }

    // Sitenin kendi sayfaları uygulamada, başka sitelere giden bağlantılar telefonun tarayıcısında açılır.
    public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
    {
        var hedef = request?.Url;
        if (hedef is null || hedef.Host == ana.SunucuHost) return false;
        ana.StartActivity(new Intent(Intent.ActionView, hedef));
        return true;
    }
}

internal class DosyaIstemcisi(MainActivity ana) : WebChromeClient
{
    public override bool OnShowFileChooser(WebView? webView, IValueCallback? filePathCallback, FileChooserParams? fileChooserParams) =>
        ana.DosyaSec(filePathCallback);
}
