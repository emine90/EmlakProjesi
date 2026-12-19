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
    public const string VarsayilanModel = "gemini-flash-latest";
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
        new(new HttpClient { Timeout = TimeSpan.FromSeconds(60) },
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

        using var istek = new HttpRequestMessage(HttpMethod.Post, $"{Adres}{Uri.EscapeDataString(Model)}:generateContent")
        {
            Content = new StringContent(govde.ToJsonString(), Encoding.UTF8, "application/json")
        };
        istek.Headers.Add("x-goog-api-key", _anahtar);
        istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        HttpResponseMessage yanit;
        try
        {
            yanit = await _http.SendAsync(istek, iptal);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !iptal.IsCancellationRequested)
        {
            throw new InvalidOperationException("Yapay zekâ servisine ulaşılamadı. İnternet bağlantını kontrol et.", e);
        }

        using (yanit)
        {
            var metin = await yanit.Content.ReadAsStringAsync(iptal);
            if (!yanit.IsSuccessStatusCode)
                throw new InvalidOperationException(HataMesaji((int)yanit.StatusCode, metin));
            return MetniAl(metin);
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
            >= 500 => "Yapay zekâ servisi şu an yanıt vermiyor. Biraz sonra tekrar dene.",
            _ => $"Yapay zekâ isteği başarısız oldu ({kod}). {ayrinti}".Trim()
        };
    }
}
