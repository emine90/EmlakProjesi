using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.Utils;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Masaustu.Formlar;

// Yalnızca danışman ve yöneticiler girebilir; hesaplar web sitesiyle ortaktır.
public class GirisFormu : XtraForm
{
    private readonly KullaniciServisi _kullanicilar;
    private readonly bool _ilkHesap;
    private readonly TextEdit _ad = new(), _eposta = new(), _sifre = new();
    private readonly LabelControl _hata = new();

    public Kullanici? Kullanici { get; private set; }

    public GirisFormu(KullaniciServisi kullanicilar)
    {
        _kullanicilar = kullanicilar;
        _ilkHesap = kullanicilar.HicKullaniciYok;

        Text = "Anahtar Emlak";
        Icon = Gorunum.Ikon();
        ClientSize = new Size(420, _ilkHesap ? 560 : 500);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var bas = new PanelControl { Dock = DockStyle.Top, Height = 170, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        bas.Appearance.BackColor = Gorunum.Lacivert;
        bas.Appearance.Options.UseBackColor = true;
        var logo = new PictureBox { Image = Gorunum.Logo(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(64, 64), Location = new Point(28, 30), BackColor = Color.Transparent };
        var marka = Yazi("anahtar.", 22, FontStyle.Bold, Color.White, new Point(28, 104));
        var alt = Yazi("Yönetim uygulaması", 10, FontStyle.Regular, Gorunum.Amber, new Point(30, 138));
        bas.Controls.AddRange([logo, marka, alt]);

        var yerlesim = new LayoutControl { Dock = DockStyle.Fill };
        yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(20);
        var baslik = new LabelControl { Text = _ilkHesap ? "İlk yönetici hesabını oluştur" : "Giriş yap" };
        baslik.Appearance.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        baslik.Appearance.ForeColor = Gorunum.Lacivert;
        Ekle(yerlesim, baslik, null);
        if (_ilkHesap) Ekle(yerlesim, _ad, "Ad soyad");
        Ekle(yerlesim, _eposta, "E-posta");
        _sifre.Properties.UseSystemPasswordChar = true;
        _sifre.Properties.NullValuePrompt = _ilkHesap ? "En az 8 karakter" : "";
        Ekle(yerlesim, _sifre, "Şifre");

        _hata.Appearance.ForeColor = Gorunum.Mercan;
        _hata.AutoSizeMode = LabelAutoSizeMode.Vertical;
        Ekle(yerlesim, _hata, null);

        var dugme = new SimpleButton { Text = _ilkHesap ? "Hesabı oluştur" : "Giriş yap", Height = 38 };
        dugme.Appearance.BackColor = Gorunum.Mor;
        dugme.Appearance.ForeColor = Color.White;
        dugme.Appearance.Options.UseBackColor = dugme.Appearance.Options.UseForeColor = true;
        dugme.Click += (_, _) => Gonder();
        Ekle(yerlesim, dugme, null);
        AcceptButton = dugme;

        Controls.Add(yerlesim);
        Controls.Add(bas);
    }

    private void Gonder()
    {
        _hata.Text = "";
        try
        {
            var kisi = _ilkHesap
                ? _kullanicilar.Kaydol(_ad.Text, _eposta.Text, _sifre.Text)
                : _kullanicilar.Giris(_eposta.Text, _sifre.Text);

            if (kisi is null)
            {
                _hata.Text = "E-posta ya da şifre yanlış.";
                return;
            }
            if (!kisi.IlanEkleyebilir)
            {
                _hata.Text = "Masaüstü uygulaması danışman ve yöneticiler içindir. Müşteriler web sitesini kullanır.";
                return;
            }
            Kullanici = kisi;
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException e)
        {
            _hata.Text = e.Message;
        }
    }

    private static void Ekle(LayoutControl yerlesim, Control kontrol, string? etiket)
    {
        var oge = yerlesim.Root.AddItem(etiket ?? "", kontrol);
        oge.TextVisible = etiket is not null;
        oge.TextLocation = Locations.Top;
    }

    private static LabelControl Yazi(string metin, float boyut, FontStyle stil, Color renk, Point yer)
    {
        var l = new LabelControl { Text = metin, Location = yer, BackColor = Color.Transparent };
        l.Appearance.Font = new Font("Segoe UI", boyut, stil);
        l.Appearance.ForeColor = renk;
        return l;
    }
}
