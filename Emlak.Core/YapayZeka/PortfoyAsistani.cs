using System.Globalization;
using System.Text;
using Emlak.Core.Modeller;

namespace Emlak.Core.YapayZeka;

/// <summary>Asistana sorulan soru ve cevabın dayanacağı veriler.</summary>
public sealed record PortfoySorusu(string Soru, IReadOnlyList<Ilan> Ilanlar, IReadOnlyList<Randevu> Randevular);

/// <summary>
/// YAPAY ZEKÂ PORTFÖY ASİSTANI: yönetici ve danışman, ofisin ilan ve randevularıyla ilgili
/// sorularını Türkçe sorar ("En pahalı m² hangi şehirde?", "Bu hafta kaç randevu var?").
/// Modele yalnızca bizim verilerimiz gönderilir ve cevabı bu verilere dayandırması istenir.
/// Kişisel bilgi (müşteri adı, telefon) gönderilmez; randevular yalnızca sayı olarak gider.
/// </summary>
public sealed class PortfoyAsistani(GeminiIstemcisi istemci) : YapayZekaGorevi<PortfoySorusu, string>(istemci)
{
    public const int EnCokIlan = 300;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Asistan ekranında tek tıkla sorulabilen örnek sorular.</summary>
    public static readonly string[] HazirSorular =
    [
        "Portföyü yöneticiye 5 cümlede özetle.",
        "m² fiyatı en yüksek ve en düşük şehirler hangileri?",
        "Ortalamaya göre fiyatı en yüksek görünen 3 ilan hangisi, neden?",
        "Hangi ilanlara hiç randevu alınmamış? Ne önerirsin?",
        "Kiralık ve satılık ilanların dağılımı nasıl?"
    ];

    protected override string Talimat => $"""
        Sen "Anahtar Emlak" ofisinin veri asistanısın. Bugün {DateTime.Today.ToString("d MMMM yyyy dddd", Tr)}.
        Sana ofisin ilan listesi ve randevu sayıları verilecek. Soruyu YALNIZCA bu verilere dayanarak Türkçe cevapla.
        - Kısa ve net ol: en fazla 8 cümle ya da kısa bir madde listesi.
        - Sayıları verilerden hesapla; tahmin ya da dış piyasa bilgisi UYDURMA.
        - İlan anarken numarasını ve başlığını yaz (ör. "No 3 · Bahçeli müstakil ev").
        - Veriler soruyu cevaplamaya yetmiyorsa bunu açıkça söyle.
        - Emlakla ve bu verilerle ilgisi olmayan soruları kibarca geri çevir.
        """;

    protected override void Dogrula(PortfoySorusu s)
    {
        if (string.IsNullOrWhiteSpace(s.Soru)) throw new ArgumentException("Bir soru yaz.");
        if (s.Soru.Length > 500) throw new ArgumentException("Soru en çok 500 karakter olabilir.");
        if (s.Ilanlar.Count == 0) throw new InvalidOperationException("Henüz hiç ilan yok; asistanın inceleyeceği bir veri yok.");
    }

    public override string MesajOlustur(PortfoySorusu s)
    {
        var randevuSayisi = s.Randevular.GroupBy(r => r.Ilan.Id).ToDictionary(g => g.Key, g => g.Count());
        var yaklasan = s.Randevular.Where(r => r.Zaman > DateTime.Now).GroupBy(r => r.Ilan.Id).ToDictionary(g => g.Key, g => g.Count());

        var m = new StringBuilder();
        m.AppendLine($"Soru: {s.Soru.Trim()}");
        m.AppendLine();
        m.AppendLine($"İLANLAR ({Math.Min(s.Ilanlar.Count, EnCokIlan)} / {s.Ilanlar.Count})");
        m.AppendLine("No | Başlık | Kategori | Tür | Şehir | İlçe | Fiyat TL | m² | m² fiyatı TL | Yayın | Özellikler | Randevu (toplam/yaklaşan)");
        foreach (var i in s.Ilanlar.OrderBy(i => i.Id).Take(EnCokIlan))
        {
            m.AppendLine(string.Join(" | ",
                i.Id, i.Baslik, i.Kategori, i.Tur == IlanTuru.Satilik ? "Satılık" : "Kiralık", i.Sehir, i.Ilce,
                i.Fiyat.ToString("0", CultureInfo.InvariantCulture), i.MetreKare.ToString("0", CultureInfo.InvariantCulture),
                i.MetreKareFiyati.ToString("0", CultureInfo.InvariantCulture),
                i.Durum == IlanDurumu.Yayinda ? "Yayında" : "Kapandı", i.Ozet,
                $"{randevuSayisi.GetValueOrDefault(i.Id)}/{yaklasan.GetValueOrDefault(i.Id)}"));
        }
        m.AppendLine();
        m.AppendLine($"RANDEVULAR: toplam {s.Randevular.Count}, yaklaşan {s.Randevular.Count(r => r.Zaman > DateTime.Now)}, " +
                     $"önümüzdeki 7 gün {s.Randevular.Count(r => r.Zaman > DateTime.Now && r.Zaman <= DateTime.Now.AddDays(7))}");
        return m.ToString();
    }

    public override string Cozumle(string yanit, PortfoySorusu s) => yanit.Trim();
}

/// <summary>
/// YAPAY ZEKÂ İLE MÜŞTERİ MESAJI: randevu için müşteriye gönderilecek kısa SMS/WhatsApp hatırlatma metni yazar.
/// Mesaj gönderilmez; danışman metni kopyalayıp kendisi gönderir.
/// KİŞİSEL VERİ: müşterinin adı modele gönderilmez; model "[AD]" yazar, ad bizim tarafta yerine konur.
/// </summary>
public sealed class MusteriMesajYazari(GeminiIstemcisi istemci) : YapayZekaGorevi<Randevu, string>(istemci)
{
    public const int EnUzunMesaj = 320;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    protected override double Sicaklik => 0.7;

    protected override string Talimat => $"""
        Sen "Anahtar Emlak" ofisinde çalışan bir emlak danışmanısın. Randevusu olan müşteriye gönderilecek
        Türkçe, kısa bir SMS / WhatsApp hatırlatma mesajı yaz.
        - En fazla {EnUzunMesaj - 20} karakter, sıcak ama resmi olmayan bir dil, en fazla 1 emoji.
        - Müşteriye hitap ederken adının yerine aynen [AD] yaz; ilanın başlığını, ilçe/şehrini, randevunun gününü ve saatini yaz.
        - Adres, telefon numarası ya da verilmeyen bir bilgi UYDURMA.
        - Sonuna "Anahtar Emlak" imzası koy. Yalnızca mesaj metnini döndür.
        """;

    public override string MesajOlustur(Randevu r) =>
        $"Müşteri adı: [AD]\nİlan: {r.IlanBasligi} ({r.Ilan.Ilce} / {r.Ilan.Sehir})\n" +
        $"Randevu: {r.Zaman.ToString("d MMMM dddd, HH:mm", Tr)}";

    public override string Cozumle(string yanit, Randevu r)
    {
        var ad = r.AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? r.AdSoyad;
        var metin = yanit.Trim().Trim('"').Replace("[AD]", ad);
        return metin.Length > EnUzunMesaj ? metin[..EnUzunMesaj].TrimEnd() : metin;
    }
}
