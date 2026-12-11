using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Forms;

namespace Emlak.Web;

// Yüklenen fotoğrafları Emlak.Web/fotograflar klasöründe saklar.
public partial class FotografDeposu(string klasor)
{
    public const long EnBuyukBoyut = 5 * 1024 * 1024;
    public const string Adres = "/fotograflar";

    public string Klasor { get; } = klasor;

    public static string Url(string dosya) => $"{Adres}/{dosya}";

    public async Task<string> KaydetAsync(IBrowserFile dosya)
    {
        if (dosya.Size > EnBuyukBoyut)
            throw new ArgumentException($"\"{dosya.Name}\" 5 MB'tan büyük.");

        using var bellek = new MemoryStream();
        await using (var akis = dosya.OpenReadStream(EnBuyukBoyut))
            await akis.CopyToAsync(bellek);
        var bayt = bellek.ToArray();

        // Uzantıya değil dosyanın içeriğine bakılır; resim gibi görünen başka dosyalar kabul edilmez.
        var uzanti = Uzanti(bayt) ?? throw new ArgumentException($"\"{dosya.Name}\" bir JPG, PNG ya da WEBP fotoğraf değil.");
        var ad = $"{Guid.NewGuid():N}{uzanti}";   // kullanıcının verdiği ad hiç kullanılmaz
        await File.WriteAllBytesAsync(Path.Combine(Klasor, ad), bayt);
        return ad;
    }

    public void Sil(string dosya)
    {
        if (!GecerliAd().IsMatch(dosya)) return;   // klasör dışına çıkmaya çalışan adları yok say
        File.Delete(Path.Combine(Klasor, dosya));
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
