using System.Globalization;
using System.Text;
using Emlak.Core.YapayZeka;

namespace Emlak.Core.Servisler;

/// <summary>
/// YAPAY ZEKÂ İLE İLAN AÇIKLAMASI: ilanın bilgilerinden (oda, m², konum...) satışa hazır bir açıklama yazdırır.
/// Ortak <see cref="YapayZekaGorevi{TGirdi, TSonuc}"/> iskeletinden türer; isteği <see cref="GeminiIstemcisi"/> gönderir.
/// API anahtarı koda yazılmaz: ortam değişkeninden (GEMINI_API_KEY) ya da ayarlardan okunur.
/// </summary>
public sealed class IlanYazari : YapayZekaGorevi<IlanFormu, string>
{
    public const string AnahtarDegiskeni = GeminiIstemcisi.AnahtarDegiskeni;
    public const string VarsayilanModel = GeminiIstemcisi.VarsayilanModel;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public IlanYazari(GeminiIstemcisi istemci) : base(istemci) { }

    public IlanYazari(HttpClient http, string? apiAnahtari, string? model = null)
        : base(new GeminiIstemcisi(http, apiAnahtari, model)) { }

    /// <summary>Anahtar verilmezse GEMINI_API_KEY ortam değişkenine bakar.</summary>
    public static IlanYazari Olustur(string? apiAnahtari = null, string? model = null) =>
        new(GeminiIstemcisi.Olustur(apiAnahtari, model));

    public string Model => Istemci.Model;

    /// <summary>Diğer yapay zekâ görevleri aynı bağlantıyı kullanabilsin diye.</summary>
    public GeminiIstemcisi Baglanti => Istemci;

    protected override double Sicaklik => 0.8;

    protected override string Talimat => """
        Sen Türkiye'de çalışan deneyimli bir emlak danışmanısın. Verilen bilgilerden Türkçe bir ilan açıklaması yaz.
        Kurallar:
        - 2 ya da 3 kısa paragraf, toplam 80-150 kelime.
        - Yalnızca verilen bilgileri kullan. Verilmeyen özellik (asansör, otopark, manzara, okula yakınlık vb.) UYDURMA.
        - Samimi ama abartısız bir dil kullan; büyük harfle bağırma, emoji kullanma.
        - Fiyatı ve iletişim bilgisini yazma; bunlar ilanda zaten ayrıca görünüyor.
        - Yalnızca açıklama metnini döndür; başlık, madde işareti ya da ek not ekleme.
        """;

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

    protected override void Dogrula(IlanFormu form)
    {
        if (string.IsNullOrWhiteSpace(form.Sehir) || string.IsNullOrWhiteSpace(form.Ilce) || form.MetreKare <= 0)
            throw new InvalidOperationException("Önce şehir, ilçe ve alan (m²) bilgilerini doldur.");
    }

    public override string MesajOlustur(IlanFormu form) => "İlan bilgileri:\n" + BilgiMetni(form);

    public override string Cozumle(string yanit, IlanFormu form) => Kisalt(yanit);

    /// <summary>İlan açıklamasını yazdırır. Hata olursa anlaşılır bir Türkçe mesajla InvalidOperationException fırlatır.</summary>
    public Task<string> AciklamaYazAsync(IlanFormu form, CancellationToken iptal = default) => CalistirAsync(form, iptal);

    /// <summary>Gemini'nin JSON cevabından açıklama metnini çıkarır (düşünme parçaları atlanır).</summary>
    public static string Cevapla(string json) => Kisalt(GeminiIstemcisi.MetniAl(json));

    private static string Kisalt(string metin)
    {
        metin = metin.Trim();
        return metin.Length > Modeller.Ilan.EnUzunAciklama ? metin[..Modeller.Ilan.EnUzunAciklama].TrimEnd() : metin;
    }
}
