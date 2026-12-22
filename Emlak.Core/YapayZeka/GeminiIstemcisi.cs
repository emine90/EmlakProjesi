using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Emlak.Core.YapayZeka;

/// <summary>Modelden düz metin mi, JSON mu isteneceği.</summary>
public enum YanitBicimi { Metin, Json }

/// <summary>
/// Google Gemini'ye HTTP ile istek gönderen tek sınıf. Tüm yapay zekâ görevleri bunu kullanır.
/// Ücretsiz anahtar: https://aistudio.google.com/apikey
/// API anahtarı koda yazılmaz: ortam değişkeninden (GEMINI_API_KEY) ya da ayarlardan okunur.
/// </summary>
public sealed class GeminiIstemcisi
{
    public const string AnahtarDegiskeni = "GEMINI_API_KEY";
    // "gemini-flash-latest" Google'ın en güncel Flash modelini gösteren takma addır; model adı eskiyince kod bozulmaz.
    public const string VarsayilanModel = "gemini-flash-lite-latest";   // hızlı model; uzun "düşünme" yapmaz
    private const string Adres = "https://generativelanguage.googleapis.com/v1beta/models/";

    private readonly HttpClient _http;
    private readonly string? _anahtar;

    public GeminiIstemcisi(HttpClient http, string? apiAnahtari, string? model = null)
    {
        _http = http;
        _anahtar = string.IsNullOrWhiteSpace(apiAnahtari) ? null : apiAnahtari.Trim();
        Model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();
    }

    /// <summary>Anahtar verilmezse GEMINI_API_KEY, model verilmezse GEMINI_MODEL ortam değişkenine bakar.</summary>
    public static GeminiIstemcisi Olustur(string? apiAnahtari = null, string? model = null) =>
        new(new HttpClient { Timeout = TimeSpan.FromSeconds(120) },
            string.IsNullOrWhiteSpace(apiAnahtari) ? Environment.GetEnvironmentVariable(AnahtarDegiskeni) : apiAnahtari,
            string.IsNullOrWhiteSpace(model) ? Environment.GetEnvironmentVariable("GEMINI_MODEL") : model);

    public string Model { get; }

    /// <summary>API anahtarı tanımlı mı? Değilse yapay zekâ düğmeleri kapalı gösterilir.</summary>
    public bool Hazir => _anahtar is not null;

    public string HazirDegilMesaji =>
        $"Yapay zekâ kapalı: aistudio.google.com/apikey adresinden ücretsiz Gemini anahtarı alıp {AnahtarDegiskeni} ortam değişkenine tanımla ve uygulamayı yeniden başlat.";

    /// <summary>
    /// Modele talimat ve mesajı gönderip cevabın metnini döndürür.
    /// Hata olursa anlaşılır bir Türkçe mesajla InvalidOperationException fırlatır.
    /// </summary>
    public async Task<string> UretAsync(string talimat, string mesaj, YanitBicimi bicim = YanitBicimi.Metin,
        double sicaklik = 0.4, CancellationToken iptal = default)
    {
        if (!Hazir) throw new InvalidOperationException(HazirDegilMesaji);

        // Yeni modeller cevaptan önce "düşünme" payı da harcar; sınır bu yüzden geniş tutuldu.
        var ayar = new JsonObject { ["maxOutputTokens"] = 4096, ["temperature"] = sicaklik };
        if (bicim == YanitBicimi.Json) ayar["responseMimeType"] = "application/json";

        var govde = new JsonObject
        {
            ["system_instruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = talimat }) },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = mesaj })
            }),
            ["generationConfig"] = ayar
        };

        var json = govde.ToJsonString();

        // Google'ın sunucusu yoğunken (500/503) birkaç saniye bekleyip tekrar denenir;
        // olmazsa daha hafif yedek modele geçilir. Kullanıcı ancak hepsi başarısız olursa hata görür.
        string? sonHata = null;
        foreach (var (model, bekleme) in Denemeler())
        {
            if (bekleme > 0) await Task.Delay(TimeSpan.FromSeconds(bekleme), iptal);
            var (kod, metin) = await GonderAsync(model, json, iptal);
            if (kod is >= 200 and < 300) return MetniAl(metin);
            sonHata = HataMesaji(kod, metin);
            if (!TekrarDenenebilir(kod)) break;
        }
        throw new InvalidOperationException(sonHata);
    }

    /// <summary>Yedek model: ana model yoğunsa ya da geç kalırsa kullanılır.</summary>
    public const string YedekModel = "gemini-flash-latest";

    /// <summary>Tek bir denemenin en uzun süresi; aşılırsa sıradaki deneme yapılır.</summary>
    public static readonly TimeSpan DenemeSuresi = TimeSpan.FromSeconds(25);

    /// <summary>Sırayla denenecek model ve öncesinde beklenecek saniye.</summary>
    private IEnumerable<(string Model, int Bekleme)> Denemeler()
    {
        yield return (Model, 0);
        if (Model != YedekModel) yield return (YedekModel, 1);
        yield return (Model, 3);
    }

    /// <summary>Sunucu tarafı geçici hatalar tekrar denenir; anahtar/kota hataları denenmez.</summary>
    public static bool TekrarDenenebilir(int kod) => kod >= 500;

    private async Task<(int Kod, string Metin)> GonderAsync(string model, string json, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, $"{Adres}{Uri.EscapeDataString(model)}:generateContent")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        istek.Headers.Add("x-goog-api-key", _anahtar);
        istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(DenemeSuresi);
        try
        {
            using var yanit = await _http.SendAsync(istek, sure.Token);
            return ((int)yanit.StatusCode, await yanit.Content.ReadAsStringAsync(sure.Token));
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            return (504, "");   // geç kaldı: sunucu tarafı gecikme sayılır, sıradaki deneme yapılır
        }
        catch (HttpRequestException e)
        {
            throw new InvalidOperationException("Yapay zekâ servisine ulaşılamadı. İnternet bağlantını kontrol et.", e);
        }
    }

    /// <summary>Gemini'nin JSON cevabından metni çıkarır (düşünme parçaları atlanır).</summary>
    public static string MetniAl(string json)
    {
        var kok = JsonNode.Parse(json);
        var parcalar = kok?["candidates"]?.AsArray().FirstOrDefault()?["content"]?["parts"]?.AsArray()
            .Where(p => p?["thought"]?.GetValue<bool>() != true)
            .Select(p => (string?)p?["text"])
            .Where(t => !string.IsNullOrWhiteSpace(t));
        var sonuc = string.Join("\n\n", parcalar ?? []).Trim();
        if (sonuc.Length == 0) throw new InvalidOperationException("Yapay zekâ boş bir cevap döndürdü, tekrar dene.");
        return sonuc;
    }

    private string HataMesaji(int kod, string govde)
    {
        string? ayrinti = null;
        try { ayrinti = (string?)JsonNode.Parse(govde)?["error"]?["message"]; } catch (JsonException) { }
        if (ayrinti?.Contains("API key not valid", StringComparison.OrdinalIgnoreCase) == true) kod = 401;
        return kod switch
        {
            401 => $"API anahtarı geçersiz. {AnahtarDegiskeni} değerini kontrol et.",
            403 => "Google bu projeye ücretsiz Gemini erişimi vermiyor. AI Studio'da yeni bir proje/anahtar dene. " + ayrinti,
            404 => $"'{Model}' modeli bulunamadı. GEMINI_MODEL ortam değişkeniyle başka bir model adı dene.",
            429 => "Ücretsiz kullanım sınırı doldu. Biraz (ya da yarına kadar) bekleyip tekrar dene.",
            >= 500 => "Google'ın yapay zekâ sunucusu şu an çok yoğun ya da geç cevap veriyor (birkaç kez denendi). Bir dakika sonra tekrar dene.",
            _ => $"Yapay zekâ isteği başarısız oldu ({kod}). {ayrinti}".Trim()
        };
    }
}
