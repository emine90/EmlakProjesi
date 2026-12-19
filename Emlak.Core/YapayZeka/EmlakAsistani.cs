using Emlak.Core.Servisler;

namespace Emlak.Core.YapayZeka;

/// <summary>
/// Uygulamadaki tüm yapay zekâ özelliklerini tek yerde toplar. Hepsi aynı <see cref="GeminiIstemcisi"/>'ni
/// (aynı API anahtarı ve bağlantı) paylaşır.
/// </summary>
public sealed class EmlakAsistani(GeminiIstemcisi istemci)
{
    public GeminiIstemcisi Istemci { get; } = istemci;
    public IlanYazari AciklamaYazari { get; } = new(istemci);
    public AkilliArama Arama { get; } = new(istemci);
    public FiyatYorumcusu FiyatYorumcusu { get; } = new(istemci);
    public PortfoyAsistani Portfoy { get; } = new(istemci);
    public MusteriMesajYazari MesajYazari { get; } = new(istemci);

    public bool Hazir => Istemci.Hazir;
    public string HazirDegilMesaji => Istemci.HazirDegilMesaji;

    /// <summary>Anahtar verilmezse GEMINI_API_KEY ortam değişkenine bakar.</summary>
    public static EmlakAsistani Olustur(string? apiAnahtari = null, string? model = null) =>
        new(GeminiIstemcisi.Olustur(apiAnahtari, model));
}
