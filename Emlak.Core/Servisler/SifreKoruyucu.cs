using System.Security.Cryptography;

namespace Emlak.Core.Servisler;

// Şifrenin kendisi hiçbir yerde saklanmaz; geri çevrilemeyen özeti (hash) saklanır.
public static class SifreKoruyucu
{
    private const int Tekrar = 210_000;

    public static string Ozetle(string sifre)
    {
        var tuz = RandomNumberGenerator.GetBytes(16);
        return $"{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(Hesapla(sifre, tuz))}";
    }

    public static bool Dogrula(string sifre, string ozet)
    {
        var parca = ozet.Split('.');
        return parca.Length == 2 && CryptographicOperations.FixedTimeEquals(
            Hesapla(sifre, Convert.FromBase64String(parca[0])), Convert.FromBase64String(parca[1]));
    }

    private static byte[] Hesapla(string sifre, byte[] tuz) =>
        Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA512, 32);
}
