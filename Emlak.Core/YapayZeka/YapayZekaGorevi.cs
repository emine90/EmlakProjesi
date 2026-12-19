using System.Text.Json;
using System.Text.Json.Nodes;

namespace Emlak.Core.YapayZeka;

/// <summary>
/// Her yapay zekâ özelliğinin ortak iskeleti (şablon metot deseni + generic):
/// girdiyi denetle → mesaja çevir → modele sor → cevabı sonuç nesnesine çevir.
/// Alt sınıf yalnızca talimatı, mesajı ve cevabın nasıl okunacağını söyler.
/// </summary>
public abstract class YapayZekaGorevi<TGirdi, TSonuc>(GeminiIstemcisi istemci)
{
    protected GeminiIstemcisi Istemci { get; } = istemci;

    /// <summary>Modelin rolü ve uyması gereken kurallar.</summary>
    protected abstract string Talimat { get; }

    protected virtual YanitBicimi Bicim => YanitBicimi.Metin;

    /// <summary>0 = hep aynı cevap, 1 = daha yaratıcı.</summary>
    protected virtual double Sicaklik => 0.4;

    public bool Hazir => Istemci.Hazir;
    public string HazirDegilMesaji => Istemci.HazirDegilMesaji;

    /// <summary>Girdiyi modele gidecek metne çevirir (internete çıkmadan test edilebilsin diye public).</summary>
    public abstract string MesajOlustur(TGirdi girdi);

    /// <summary>Modelin cevabını sonuç nesnesine çevirir; cevap bozuksa InvalidOperationException.</summary>
    public abstract TSonuc Cozumle(string yanit, TGirdi girdi);

    /// <summary>Girdi eksikse istek gönderilmeden anlaşılır bir hata verilir.</summary>
    protected virtual void Dogrula(TGirdi girdi) { }

    public async Task<TSonuc> CalistirAsync(TGirdi girdi, CancellationToken iptal = default)
    {
        if (!Hazir) throw new InvalidOperationException(HazirDegilMesaji);
        Dogrula(girdi);
        var yanit = await Istemci.UretAsync(Talimat, MesajOlustur(girdi), Bicim, Sicaklik, iptal);
        return Cozumle(yanit, girdi);
    }

    /// <summary>JSON cevabı okur; model bazen ```json ... ``` içine sarar, o da temizlenir.</summary>
    protected static JsonObject JsonOku(string yanit)
    {
        var metin = yanit.Trim();
        if (metin.StartsWith("```"))
        {
            int bas = metin.IndexOf('\n'), son = metin.LastIndexOf("```", StringComparison.Ordinal);
            if (bas > 0 && son > bas) metin = metin[(bas + 1)..son];
        }
        try
        {
            return JsonNode.Parse(metin) as JsonObject
                ?? throw new InvalidOperationException("Yapay zekâ beklenmeyen bir cevap verdi, tekrar dene.");
        }
        catch (JsonException e)
        {
            throw new InvalidOperationException("Yapay zekânın cevabı okunamadı, tekrar dene.", e);
        }
    }

    protected static string? Yazi(JsonObject j, string alan) =>
        j[alan] is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null;

    protected static decimal? Sayi(JsonObject j, string alan)
    {
        if (j[alan] is not JsonValue v) return null;
        if (v.TryGetValue<decimal>(out var d)) return d >= 0 ? d : null;
        if (v.TryGetValue<string>(out var s) && decimal.TryParse(s, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out d)) return d >= 0 ? d : null;
        return null;
    }
}
