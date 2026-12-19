using DevExpress.XtraEditors;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Masaustu.Formlar;

/// <summary>Yöneticinin yeni bir danışman ya da müşteri hesabı açtığı pencere.</summary>
public sealed class KullaniciFormu : KisaForm
{
    private readonly Kullanici _yonetici;
    private readonly KullaniciServisi _kullanicilar;
    private readonly TextEdit _ad = new(), _eposta = new(), _sifre = new(), _sifreTekrar = new();
    private readonly ComboBoxEdit _rol = Liste("Danışman", "Müşteri");

    public KullaniciFormu(Kullanici yonetici, KullaniciServisi kullanicilar)
        : base("Yeni kullanıcı", "Hesabı aç", 440)
    {
        _yonetici = yonetici;
        _kullanicilar = kullanicilar;
        _ad.Properties.MaxLength = 60;
        _eposta.Properties.MaxLength = 100;
        _sifre.Properties.UseSystemPasswordChar = _sifreTekrar.Properties.UseSystemPasswordChar = true;
        _sifre.Properties.NullValuePrompt = "En az 8 karakter";
        _rol.SelectedIndex = 0;

        Alan(_ad, "Ad soyad");
        Alan(_eposta, "E-posta");
        Alan(_sifre, "Geçici şifre (kişi ilk girişten sonra değiştirmeli)");
        Alan(_sifreTekrar, "Şifre tekrar");
        Alan(_rol, "Rol");
    }

    protected override bool Kaydet()
    {
        if (string.IsNullOrWhiteSpace(_ad.Text)) Hata(_ad, "Ad soyad boş olamaz.");
        if (!_eposta.Text.Contains('@')) Hata(_eposta, "Geçerli bir e-posta yaz.");
        if (_sifre.Text.Length < 8) Hata(_sifre, "Şifre en az 8 karakter olmalı.");
        else if (_sifre.Text != _sifreTekrar.Text) Hata(_sifreTekrar, "Şifreler aynı değil.");
        if (Hatalar.HasErrors) return false;

        var yeni = _kullanicilar.Kaydol(_ad.Text, _eposta.Text, _sifre.Text);   // yeni hesap müşteri olarak açılır
        if (_rol.Text == "Danışman") _kullanicilar.RolDegistir(_yonetici, yeni.Id, "Danışman");
        return true;
    }
}
