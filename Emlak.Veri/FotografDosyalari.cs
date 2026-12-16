using System.Text.RegularExpressions;

namespace Emlak.Veri;

// Fotoğraf dosyalarını kaydeder ve siler. Web sitesi de masaüstü uygulaması da bunu kullanır.
public static partial class FotografDosyalari
{
    public const long EnBuyukBoyut = 5 * 1024 * 1024;

    public static string Yol(string dosya) => Path.Combine(VeriYolu.Fotograflar, dosya);

    /// <summary>Fotoğrafı kaydeder ve verilen yeni dosya adını döndürür.</summary>
    /// <param name="ad">Kullanıcının dosya adı; yalnızca hata mesajında kullanılır.</param>
    public static string Kaydet(byte[] bayt, string ad)
    {
        if (bayt.LongLength > EnBuyukBoyut)
            throw new ArgumentException($"\"{ad}\" 5 MB'tan büyük.");

        // Uzantıya değil dosyanın içeriğine bakılır; resim gibi görünen başka dosyalar kabul edilmez.
        var uzanti = Uzanti(bayt) ?? throw new ArgumentException($"\"{ad}\" bir JPG, PNG ya da WEBP fotoğraf değil.");
        var yeniAd = $"{Guid.NewGuid():N}{uzanti}";   // kullanıcının verdiği ad hiç kullanılmaz
        File.WriteAllBytes(Yol(yeniAd), bayt);
        return yeniAd;
    }

    public static void Sil(string dosya)
    {
        if (!GecerliAd().IsMatch(dosya)) return;   // klasör dışına çıkmaya çalışan adları yok say
        try { File.Delete(Yol(dosya)); }
        catch (IOException) { }   // açık olan dosya silinemezse ilan yine silinmiş olur
    }

    private static string? Uzanti(byte[] b) => b switch
    {
        [0xFF, 0xD8, 0xFF, ..] => ".jpg",
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => ".png",
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P', ..] => ".webp",
        _ => null
    };

    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|webp)$")]
    private static partial Regex GecerliAd();
}
