using System.Net.Mail;
using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

public class KullaniciServisi(IVeriDeposu depo)
{
    private readonly List<KullaniciKaydi> _kayitlar = depo.KullanicilariOku();
    private readonly Lock _kilit = new();

    public bool HicKullaniciYok { get { lock (_kilit) return _kayitlar.Count == 0; } }

    public List<Kullanici> Tumu { get { lock (_kilit) return _kayitlar.Select(Uret).ToList(); } }

    public Kullanici? Bul(int id)
    {
        lock (_kilit) return _kayitlar.FirstOrDefault(k => k.Id == id) is { } k ? Uret(k) : null;
    }

    /// <summary>Yeni hesap açar. İlk açılan hesap yönetici olur, sonrakiler müşteri.</summary>
    public Kullanici Kaydol(string adSoyad, string eposta, string sifre)
    {
        if (string.IsNullOrWhiteSpace(adSoyad)) throw new ArgumentException("Adını yazmalısın.");
        if (!MailAddress.TryCreate(eposta.Trim(), out _)) throw new ArgumentException("E-posta adresi hatalı.");
        if (sifre.Length < 8) throw new ArgumentException("Şifre en az 8 karakter olmalı.");

        var ozet = SifreKoruyucu.Ozetle(sifre);
        lock (_kilit)
        {
            if (_kayitlar.Any(k => k.Eposta == Duzelt(eposta)))
                throw new ArgumentException("Bu e-posta ile zaten bir hesap var.");

            var kayit = new KullaniciKaydi(_kayitlar.Select(k => k.Id).DefaultIfEmpty().Max() + 1,
                adSoyad.Trim(), Duzelt(eposta), _kayitlar.Count == 0 ? "Yönetici" : "Müşteri", ozet);
            depo.KullaniciYaz(kayit);
            _kayitlar.Add(kayit);
            return Uret(kayit);
        }
    }

    /// <summary>E-posta ve şifre doğruysa kullanıcıyı, değilse null döndürür.</summary>
    public Kullanici? Giris(string eposta, string sifre)
    {
        KullaniciKaydi? kayit;
        lock (_kilit) kayit = _kayitlar.FirstOrDefault(k => k.Eposta == Duzelt(eposta));
        return kayit is not null && SifreKoruyucu.Dogrula(sifre, kayit.SifreOzeti) ? Uret(kayit) : null;
    }

    public void RolDegistir(Kullanici degistiren, int kullaniciId, string yeniRol)
    {
        if (!degistiren.PaneliGorebilir) throw new UnauthorizedAccessException($"{degistiren.Rol} rol değiştiremez.");
        if (yeniRol is not ("Müşteri" or "Danışman")) throw new ArgumentException("Bu rol verilemez.");
        lock (_kilit)
        {
            int i = _kayitlar.FindIndex(k => k.Id == kullaniciId);
            if (i < 0 || _kayitlar[i].Rol == "Yönetici") throw new ArgumentException("Bu kullanıcının rolü değiştirilemez.");
            var yeni = _kayitlar[i] with { Rol = yeniRol };
            depo.KullaniciYaz(yeni);
            _kayitlar[i] = yeni;
        }
    }

    private static string Duzelt(string eposta) => eposta.Trim().ToLowerInvariant();

    private static Kullanici Uret(KullaniciKaydi k) => k.Rol switch
    {
        "Yönetici" => new Yonetici(k.Id, k.AdSoyad, k.Eposta),
        "Danışman" => new Danisman(k.Id, k.AdSoyad, k.Eposta),
        _ => new Musteri(k.Id, k.AdSoyad, k.Eposta)
    };
}
