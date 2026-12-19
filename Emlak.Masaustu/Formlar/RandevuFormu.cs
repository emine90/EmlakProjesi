using DevExpress.XtraEditors;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Masaustu.Formlar;

/// <summary>Telefonla arayan müşteri için danışmanın randevu açtığı pencere.</summary>
public sealed class RandevuFormu : KisaForm
{
    private readonly RandevuServisi _randevular;
    private readonly ComboBoxEdit _ilan, _saat = Liste();
    private readonly DateEdit _gun = new();
    private readonly TextEdit _ad = new(), _telefon = new();

    // Açılır listede ilan ve saatin okunur görünmesi için küçük sarmalayıcılar.
    private sealed record IlanSecenegi(Ilan Ilan)
    {
        public override string ToString() => $"No {Ilan.Id} · {Ilan.Baslik} ({Ilan.Sehir})";
    }

    private sealed record SaatSecenegi(DateTime Zaman)
    {
        public override string ToString() => Zaman.ToString("HH:mm");
    }

    public RandevuFormu(IlanServisi ilanlar, RandevuServisi randevular, Ilan? seciliIlan)
        : base("Yeni randevu", "Randevuyu kaydet", 470)
    {
        _randevular = randevular;
        var secenekler = ilanlar.Tumu.Where(i => i.Durum == IlanDurumu.Yayinda).Select(i => new IlanSecenegi(i)).ToArray();
        _ilan = Liste(secenekler);
        _ilan.SelectedItem = secenekler.FirstOrDefault(s => s.Ilan.Id == seciliIlan?.Id) ?? secenekler.FirstOrDefault();

        _gun.Properties.MinValue = DateTime.Today;
        _gun.Properties.MaxValue = DateTime.Today.AddMonths(3);
        _gun.DateTime = DateTime.Today.AddDays(1);
        _ad.Properties.MaxLength = 60;
        _telefon.Properties.MaxLength = 20;
        _telefon.Properties.NullValuePrompt = "05xx xxx xx xx";

        Alan(_ilan, "İlan (yalnızca yayındakiler)");
        Alan(_gun, "Gün");
        Alan(_saat, "Saat (o gün boş olanlar)");
        Alan(_ad, "Müşterinin adı soyadı");
        Alan(_telefon, "Telefon");

        _ilan.SelectedIndexChanged += (_, _) => SaatleriDoldur();
        _gun.EditValueChanged += (_, _) => SaatleriDoldur();
        SaatleriDoldur();
    }

    private void SaatleriDoldur()
    {
        _saat.Properties.Items.Clear();
        if (_ilan.SelectedItem is IlanSecenegi s)
            _saat.Properties.Items.AddRange(_randevular.BosSaatler(s.Ilan, _gun.DateTime).Select(z => new SaatSecenegi(z)).ToArray());
        _saat.SelectedIndex = _saat.Properties.Items.Count > 0 ? 0 : -1;
        _saat.Properties.NullValuePrompt = _saat.Properties.Items.Count == 0 ? "Bu gün boş saat yok" : "";
    }

    protected override bool Kaydet()
    {
        if (_ilan.SelectedItem is not IlanSecenegi ilan) Hata(_ilan, "Bir ilan seç.");
        if (_saat.SelectedItem is not SaatSecenegi) Hata(_saat, "Boş bir saat seç; yoksa başka bir gün dene.");
        if (string.IsNullOrWhiteSpace(_ad.Text)) Hata(_ad, "Ad soyad boş olamaz.");
        if (_telefon.Text.Count(char.IsDigit) is < 10 or > 13) Hata(_telefon, "Telefon numarası eksik ya da hatalı.");
        if (Hatalar.HasErrors) return false;

        // Kurallar (geçmiş saat, dolu saat, kapalı ilan) Randevu sınıfında ve serviste de denetlenir.
        var zaman = ((SaatSecenegi)_saat.SelectedItem!).Zaman;
        _randevular.Al(new Randevu(((IlanSecenegi)_ilan.SelectedItem!).Ilan, _ad.Text, _telefon.Text, zaman));
        return true;
    }
}
