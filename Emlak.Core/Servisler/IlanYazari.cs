using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Emlak.Core.Servisler;

/// <summary>
/// YAPAY ZEKÂ: ilanın bilgilerinden (oda, m², konum, fiyat...) satışa hazır bir ilan açıklaması yazdırır.
/// Google'ın Gemini modelini doğrudan HTTP ile çağırır; ek paket gerekmez.
/// Ücretsiz anahtar: https://aistudio.google.com/apikey
/// API anahtarı koda yazılmaz: ortam değişkeninden (GEMINI_API_KEY) ya da ayarlardan okunur.
/// </summary>
public sealed class IlanYazari
{
    public const string AnahtarDegiskeni = "GEMINI_API_KEY";
    // "gemini-flash-latest" Google'ın en güncel Flash modelini gösteren takma addır; model adı eskiyince kod bozulmaz.
    public const string VarsayilanModel = "gemini-flash-latest";
    private const string Adres = "https://generativelanguage.googleapis.com/v1beta/models/";
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private const string Talimat = """
        Sen Türkiye'de çalışan deneyimli bir emlak danışmanısın. Verilen bilgilerden Türkçe bir ilan açıklaması yaz.
        Kurallar:
        - 2 ya da 3 kısa paragraf, toplam 80-150 kelime.
        - Yalnızca verilen bilgileri kullan. Verilmeyen özellik (asansör, otopark, manzara, okula yakınlık vb.) UYDURMA.
        - Samimi ama abartısız bir dil kullan; büyük harfle bağırma, emoji kullanma.
        - Fiyatı ve iletişim bilgisini yazma; bunlar ilanda zaten ayrıca görünüyor.
        - Yalnızca açıklama metnini döndür; başlık, madde işareti ya da ek not ekleme.
        """;

    private readonly HttpClient _http;
    private readonly string? _anahtar;

    public IlanYazari(HttpClient http, string? apiAnahtari, string? model = null)
    {
        _http = http;
        _anahtar = string.IsNullOrWhiteSpace(apiAnahtari) ? null : apiAnahtari.Trim();
        Model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();
    }

    /// <summary>Anahtar verilmezse GEMINI_API_KEY ortam değişkenine bakar.</summary>
    public static IlanYazari Olustur(string? apiAnahtari = null, string? model = null) =>
        new(new HttpClient { Timeout = TimeSpan.FromSeconds(60) },
            string.IsNullOrWhiteSpace(apiAnahtari) ? Environment.GetEnvironmentVariable(AnahtarDegiskeni) : apiAnahtari,
            string.IsNullOrWhiteSpace(model) ? Environment.GetEnvironmentVariable("GEMINI_MODEL") : model);

    public string Model { get; }

    /// <summary>API anahtarı tanımlı mı? Değilse düğme kapalı gösterilir.</summary>
    public bool Hazir => _anahtar is not null;

    public string HazirDegilMesaji =>
        $"Yapay zekâ kapalı: aistudio.google.com/apikey adresinden ücretsiz Gemini anahtarı alıp {AnahtarDegiskeni} ortam değişkenine tanımla ve uygulamayı yeniden başlat.";

    /// <summary>Modele gönderilecek ilan bilgileri. Test edilebilsin diye ayrı tutuldu.</summary>
    public static string BilgiMetni(IlanFormu f)
    {
        var s = new StringBuilder();
        s.AppendLine($"Kategori: {f.Kategori}");
        s.AppendLine($"Durum: {(f.Tur == Modeller.IlanTuru.Satilik ? "Satılık" : "Kiralık")}");
        if (!string.IsNullOrWhiteSpace(f.Baslik)) s.AppendLine($"Başlık: {f.Baslik.Trim()}");
        s.AppendLine($"Konum: {f.Ilce.Trim()} / {f.Sehir}");
        s.AppendLine($"Alan: {f.MetreKare.ToString("0.#", Tr)} m²");
        switch (f.Kategori)
        {
            case "Konut":
                s.AppendLine($"Oda: {f.OdaSayisi}+1");
                s.AppendLine($"Bina yaşı: {f.BinaYasi}");
                s.AppendLine($"Eşyalı: {(f.Esyali ? "Evet" : "Hayır")}");
                break;
            case "Arsa":
                s.AppendLine($"İmar: {(f.Imarli ? "İmarlı" : "İmarsız")}");
                break;
            default:
                s.AppendLine($"Kullanım amacı: {f.KullanimAmaci}");
                break;
        }
        if (!string.IsNullOrWhiteSpace(f.Aciklama))
            s.AppendLine($"Danışmanın notları (bunlardan yararlan): {f.Aciklama.Trim()}");
        return s.ToString();
    }

    /// <summary>İlan açıklamasını yazdırır. Hata olursa anlaşılır bir Türkçe mesajla InvalidOperationException fırlatır.</summary>
    public async Task<string> AciklamaYazAsync(IlanFormu form, CancellationToken iptal = default)
    {
        if (!Hazir) throw new InvalidOperationException(HazirDegilMesaji);
        if (string.IsNullOrWhiteSpace(form.Sehir) || string.IsNullOrWhiteSpace(form.Ilce) || form.MetreKare <= 0)
            throw new InvalidOperationException("Önce şehir, ilçe ve alan (m²) bilgilerini doldur.");

        var govde = new JsonObject
        {
            ["system_instruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = Talimat }) },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = "İlan bilgileri:\n" + BilgiMetni(form) })
            }),
            // Yeni modeller cevaptan önce "düşünme" payı da harcar; sınır bu yüzden geniş tutuldu.
            ["generationConfig"] = new JsonObject { ["maxOutputTokens"] = 4096, ["temperature"] = 0.8 }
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
            return Cevapla(metin);
        }
    }

    /// <summary>Gemini'nin JSON cevabından metni çıkarır (düşünme parçaları atlanır).</summary>
    public static string Cevapla(string json)
    {
        var kok = JsonNode.Parse(json);
        var parcalar = kok?["candidates"]?.AsArray().FirstOrDefault()?["content"]?["parts"]?.AsArray()
            .Where(p => p?["thought"]?.GetValue<bool>() != true)
            .Select(p => (string?)p?["text"])
            .Where(t => !string.IsNullOrWhiteSpace(t));
        var sonuc = string.Join("\n\n", parcalar ?? []).Trim();
        if (sonuc.Length == 0) throw new InvalidOperationException("Yapay zekâ boş bir cevap döndürdü, tekrar dene.");
        return sonuc.Length > Modeller.Ilan.EnUzunAciklama ? sonuc[..Modeller.Ilan.EnUzunAciklama].TrimEnd() : sonuc;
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
