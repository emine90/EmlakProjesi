using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Emlak.Core.Harita;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;

namespace Emlak.Masaustu.Formlar;

/// <summary>Yeni ilan ekleme ve var olan ilanı düzenleme penceresi.</summary>
public class IlanDuzenleFormu : XtraForm
{
    private readonly Kullanici _kullanici;
    private readonly IlanServisi _ilanlar;
    private readonly IlanYazari _yazari;
    private readonly Ilan? _ilan;
    private readonly DXErrorProvider _hatalar = new();

    private readonly TextEdit _baslik = new(), _ilce = new(), _kullanim = new();
    private readonly ComboBoxEdit _kategori = Liste("Konut", "Arsa", "İş Yeri"), _tur = Liste("Satılık", "Kiralık"), _sehir = Liste(Sehirler.Tumu);
    private readonly SpinEdit _fiyat = Sayi(0, 1_000_000_000, 10_000, "N0"), _metreKare = Sayi(0, 1_000_000, 5, "N0"),
        _enlem = Sayi(35, 43, 0.001m, "0.0000"), _boylam = Sayi(25, 45, 0.001m, "0.0000"),
        _oda = Sayi(1, 20, 1, "N0"), _binaYasi = Sayi(0, 200, 1, "N0");
    private readonly CheckEdit _esyali = new() { Text = "Eşyalı" }, _imarli = new() { Text = "İmarlı" };
    private readonly MemoEdit _aciklama = new();
    private readonly SimpleButton _aiDugme = new() { Text = "Yapay zekâ ile yaz", Size = new Size(160, 36), Anchor = AnchorStyles.Left | AnchorStyles.Top };
    private LayoutControlItem _odaOge = null!, _yasOge = null!, _esyaliOge = null!, _imarliOge = null!, _kullanimOge = null!;

    public IlanDuzenleFormu(Kullanici kullanici, IlanServisi ilanlar, IlanYazari yazari, Ilan? ilan)
    {
        _kullanici = kullanici;
        _ilanlar = ilanlar;
        _yazari = yazari;
        _ilan = ilan;

        Text = ilan is null ? "Yeni ilan" : $"İlanı düzenle — No {ilan.Id}";
        Icon = Gorunum.Ikon();
        ClientSize = new Size(620, 740);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        AlanlariKur();
        DugmeleriKur();
        if (ilan is not null) Doldur(ilan);
        else
        {
            _kategori.SelectedIndex = 0;
            _tur.SelectedIndex = 0;
            _oda.Value = 2;
        }
        KategoriyeGoreGoster();
    }

    private void AlanlariKur()
    {
        var y = new LayoutControl { Dock = DockStyle.Fill };
        y.BeginUpdate();
        y.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);

        Oge(y, _baslik, "Başlık");
        var kategori = Oge(y, _kategori, "Kategori");
        Oge(y, _tur, "Satılık / kiralık").Move(kategori, InsertType.Right);
        var fiyat = Oge(y, _fiyat, "Fiyat (TL)");
        Oge(y, _metreKare, "Alan (m²)").Move(fiyat, InsertType.Right);
        var sehir = Oge(y, _sehir, "Şehir");
        Oge(y, _ilce, "İlçe").Move(sehir, InsertType.Right);
        var enlem = Oge(y, _enlem, "Enlem");
        Oge(y, _boylam, "Boylam").Move(enlem, InsertType.Right);
        _odaOge = Oge(y, _oda, "Oda sayısı");
        _yasOge = Oge(y, _binaYasi, "Bina yaşı");
        _yasOge.Move(_odaOge, InsertType.Right);
        _esyaliOge = Oge(y, _esyali, null);
        _imarliOge = Oge(y, _imarli, null);
        _kullanimOge = Oge(y, _kullanim, "Kullanım amacı (ör. Mağaza, Ofis)");
        var aciklama = Oge(y, _aciklama, "Açıklama (birkaç not yazıp yapay zekâya tamamlatabilirsin)");
        aciklama.SizeConstraintsType = SizeConstraintsType.Custom;
        aciklama.MinSize = new Size(100, 150);
        aciklama.MaxSize = new Size(0, 150);
        y.Root.AddItem(new EmptySpaceItem());
        y.EndUpdate();
        Controls.Add(y);

        _kategori.SelectedIndexChanged += (_, _) => KategoriyeGoreGoster();
        // Şehir seçilince konum o ilin ortasına gelir; istenirse elle düzeltilir.
        _sehir.SelectedIndexChanged += (_, _) =>
        {
            if (TurkiyeSekli.Merkez(_sehir.Text) is { } m)
            {
                _enlem.Value = (decimal)m.Enlem;
                _boylam.Value = (decimal)m.Boylam;
            }
        };
        _ilce.Properties.MaxLength = 40;
        _baslik.Properties.MaxLength = 80;
        _baslik.Properties.NullValuePrompt = "Örnek: Parka bakan geniş daire";
        _aciklama.Properties.MaxLength = Ilan.EnUzunAciklama;
        _aciklama.Properties.WordWrap = true;
        _aciklama.Properties.ScrollBars = ScrollBars.Vertical;
    }

    private void DugmeleriKur()
    {
        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 60, BorderStyle = BorderStyles.NoBorder };
        var kaydet = new SimpleButton { Text = _ilan is null ? "Yayına al" : "Kaydet", Size = new Size(120, 36), Anchor = AnchorStyles.Right | AnchorStyles.Top };
        kaydet.Appearance.BackColor = Gorunum.Mor;
        kaydet.Appearance.ForeColor = Color.White;
        kaydet.Appearance.Options.UseBackColor = kaydet.Appearance.Options.UseForeColor = true;
        var vazgec = new SimpleButton { Text = "Vazgeç", Size = new Size(100, 36), Anchor = AnchorStyles.Right | AnchorStyles.Top, DialogResult = DialogResult.Cancel };
        alt.Controls.AddRange([kaydet, vazgec, _aiDugme]);
        _aiDugme.Location = new Point(16, 12);
        _aiDugme.Click += async (_, _) => await AciklamaYaz();
        if (!_yazari.Hazir)
        {
            _aiDugme.Enabled = false;
            _aiDugme.ToolTip = _yazari.HazirDegilMesaji;
        }
        alt.Resize += (_, _) =>
        {
            kaydet.Location = new Point(alt.Width - kaydet.Width - 16, 12);
            vazgec.Location = new Point(kaydet.Left - vazgec.Width - 8, 12);
        };
        kaydet.Click += (_, _) => Kaydet();
        AcceptButton = kaydet;
        CancelButton = vazgec;
        Controls.Add(alt);
    }

    private void Doldur(Ilan ilan)
    {
        var f = IlanFabrikasi.FormaCevir(ilan);
        _baslik.Text = f.Baslik;
        _kategori.Text = f.Kategori;
        _tur.SelectedIndex = f.Tur == IlanTuru.Satilik ? 0 : 1;
        _fiyat.Value = f.Fiyat;
        _metreKare.Value = (decimal)f.MetreKare;
        _sehir.Text = f.Sehir;
        _ilce.Text = f.Ilce;
        _enlem.Value = (decimal)f.Enlem;   // şehir seçilince değişen konumu ilanın kendi konumuyla düzelt
        _boylam.Value = (decimal)f.Boylam;
        _oda.Value = f.OdaSayisi;
        _binaYasi.Value = f.BinaYasi;
        _esyali.Checked = f.Esyali;
        _imarli.Checked = f.Imarli;
        _kullanim.Text = f.KullanimAmaci;
        _aciklama.Text = f.Aciklama;
    }

    // Kategoriye göre yalnızca anlamlı alanlar görünür: oda sayısı konutta, imar arsada vardır.
    private void KategoriyeGoreGoster()
    {
        var k = _kategori.Text;
        LayoutVisibility Goster(bool g) => g ? LayoutVisibility.Always : LayoutVisibility.Never;
        _odaOge.Visibility = _yasOge.Visibility = _esyaliOge.Visibility = Goster(k == "Konut");
        _imarliOge.Visibility = Goster(k == "Arsa");
        _kullanimOge.Visibility = Goster(k == "İş Yeri");
    }

    private void Kaydet()
    {
        if (!Dogrula()) return;
        try
        {
            if (_ilan is null) _ilanlar.Ekle(_kullanici, FormuOku());
            else _ilanlar.Guncelle(_kullanici, _ilan.Id, FormuOku());
            DialogResult = DialogResult.OK;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(this, e.Message, "İlan kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // YAPAY ZEKÂ: formdaki bilgilerden açıklama yazdırır; beklerken pencere donmaz (async/await).
    private async Task AciklamaYaz()
    {
        _aiDugme.Enabled = false;
        _aiDugme.Text = "Yazılıyor…";
        UseWaitCursor = true;
        try
        {
            _aciklama.Text = await _yazari.AciklamaYazAsync(FormuOku());
        }
        catch (InvalidOperationException e)
        {
            XtraMessageBox.Show(this, e.Message, "Açıklama yazılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
            _aiDugme.Text = "Yapay zekâ ile yaz";
            _aiDugme.Enabled = true;
        }
    }

    private IlanFormu FormuOku() => new()
    {
        Kategori = _kategori.Text,
        Tur = _tur.SelectedIndex == 0 ? IlanTuru.Satilik : IlanTuru.Kiralik,
        Baslik = _baslik.Text.Trim(),
        Fiyat = _fiyat.Value,
        MetreKare = (double)_metreKare.Value,
        Sehir = _sehir.Text,
        Ilce = _ilce.Text.Trim(),
        Enlem = (double)_enlem.Value,
        Boylam = (double)_boylam.Value,
        OdaSayisi = (int)_oda.Value,
        BinaYasi = (int)_binaYasi.Value,
        Esyali = _esyali.Checked,
        Imarli = _imarli.Checked,
        KullanimAmaci = string.IsNullOrWhiteSpace(_kullanim.Text) ? "Mağaza" : _kullanim.Text.Trim(),
        Aciklama = _aciklama.Text ?? ""
    };

    // GİRDİ DOĞRULAMA: hatalı alanın yanında kırmızı simge ve açıklama çıkar.
    private bool Dogrula()
    {
        _hatalar.ClearErrors();
        void Hata(Control c, string m) => _hatalar.SetError(c, m, ErrorType.Critical);
        if (string.IsNullOrWhiteSpace(_baslik.Text)) Hata(_baslik, "Başlık boş olamaz.");
        if (_fiyat.Value <= 0) Hata(_fiyat, "Fiyat sıfırdan büyük olmalı.");
        if (_metreKare.Value <= 0) Hata(_metreKare, "Alan sıfırdan büyük olmalı.");
        if (!Sehirler.Tumu.Contains(_sehir.Text)) Hata(_sehir, "Listeden bir şehir seç.");
        if (string.IsNullOrWhiteSpace(_ilce.Text)) Hata(_ilce, "İlçe boş olamaz.");
        return !_hatalar.HasErrors;
    }

    // ---------- Yardımcılar ----------
    private static LayoutControlItem Oge(LayoutControl y, Control c, string? etiket)
    {
        var oge = y.Root.AddItem(etiket ?? "", c);
        oge.TextVisible = etiket is not null;
        oge.TextLocation = Locations.Top;
        return oge;
    }

    private static ComboBoxEdit Liste(params string[] secenekler)
    {
        var c = new ComboBoxEdit();
        c.Properties.Items.AddRange(secenekler);
        c.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // yalnızca listeden seçilir
        c.Properties.DropDownRows = 12;
        return c;
    }

    private static SpinEdit Sayi(decimal en, decimal ust, decimal adim, string bicim)
    {
        var s = new SpinEdit();
        s.Properties.MinValue = en;
        s.Properties.MaxValue = ust;
        s.Properties.Increment = adim;
        s.Properties.IsFloatValue = bicim != "N0";
        s.Properties.DisplayFormat.FormatType = FormatType.Numeric;
        s.Properties.DisplayFormat.FormatString = bicim;
        s.Properties.EditFormat.FormatType = FormatType.Numeric;
        s.Properties.EditFormat.FormatString = bicim == "N0" ? "N0" : bicim;
        s.Value = en;
        return s;
    }
}
