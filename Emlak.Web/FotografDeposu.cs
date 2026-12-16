using Emlak.Veri;
using Microsoft.AspNetCore.Components.Forms;

namespace Emlak.Web;

// Tarayıcıdan yüklenen fotoğrafı okuyup ortak fotoğraf klasörüne kaydeder.
public class FotografDeposu
{
    public const string Adres = "/fotograflar";

    public static string Url(string dosya) => $"{Adres}/{dosya}";

    public async Task<string> KaydetAsync(IBrowserFile dosya)
    {
        if (dosya.Size > FotografDosyalari.EnBuyukBoyut)
            throw new ArgumentException($"\"{dosya.Name}\" 5 MB'tan büyük.");
        using var bellek = new MemoryStream();
        await using (var akis = dosya.OpenReadStream(FotografDosyalari.EnBuyukBoyut))
            await akis.CopyToAsync(bellek);
        return FotografDosyalari.Kaydet(bellek.ToArray(), dosya.Name);
    }

    public void Sil(string dosya) => FotografDosyalari.Sil(dosya);
}
