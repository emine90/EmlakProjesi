using System.IO;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Emlak.Core.Harita;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;
using Emlak.Veri;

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
    // Fotoğraflar: listedeki ilk fotoğraf kapak olur. Bu pencerede yeni kaydedilen dosyalar
    // vazgeçilirse diskten silinir; listeden çıkarılanlar ancak kaydedince silinir.
    private readonly List<string> _fotograflar = [];
    private readonly List<string> _yeniDosyalar = [];
    private readonly FlowLayoutPanel _fotoSeridi = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false };
    private readonly SimpleButton _fotoDugme = new() { Text = "Fotoğraf ekle", Size = new Size(110, 84) };
    private bool _kaydedildi;
    private LayoutControlItem _odaOge = null!, _yasOge = null!, _esyaliOge = null!, _imarliOge = null!, _kullanimOge = null!;

    public IlanDuzenleFormu(Kullanici kullanici, IlanServisi ilanlar, IlanYazari yazari, Ilan? ilan)
    {
        _kullanici = kullanici;
        _ilanlar = ilanlar;
        _yazari = yazari;
        _ilan = ilan;

        Text = ilan is null ? "Yeni ilan" : $"İlanı düzenle — No {ilan.Id}";
        Icon = Gorunum.Ikon();
        ClientSize = new Size(620, 860);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        AlanlariKur();
        DugmeleriKur();
        if (ilan is not null)
        {
            Doldur(ilan);
            _fotograflar.AddRange(ilan.Fotograflar);
        }
        else
        {
            _kategori.SelectedIndex = 0;
            _tur.SelectedIndex = 0;
            _oda.Value = 2;
        }
        KategoriyeGoreGoster();
        FotograflariGoster();
        FormClosed += (_, _) =>
        {
            // Kaydedilmeden kapatıldıysa bu pencerede yüklenen dosyalar boşta kalmasın.
            if (!_kaydedildi) foreach (var d in _yeniDosyalar) FotografDosyalari.Sil(d);
        };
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
        aciklama.MinSize = new Size(100, 130);
        aciklama.MaxSize = new Size(0, 130);
        y.Root.AddItem(new EmptySpaceItem());
        y.EndUpdate();
        Controls.Add(y);
        Controls.Add(FotografBolumu());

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

    // Fotoğraf şeridi formun altında ayrı bir bölümdür; içindeki küçük resimler yana doğru kayar.
    private Control FotografBolumu()
    {
        var bolum = new PanelControl { Dock = DockStyle.Bottom, Height = 138, BorderStyle = BorderStyles.NoBorder, Padding = new System.Windows.Forms.Padding(16, 0, 16, 4) };
        var baslik = new LabelControl
        {
            Text = $"Fotoğraflar (en çok {Ilan.EnCokFotograf}; ilki kapak olur — JPG, PNG, WEBP, en çok 5 MB)",
            Dock = DockStyle.Top,
            Padding = new System.Windows.Forms.Padding(0, 0, 0, 6)
        };
        bolum.Controls.Add(_fotoSeridi);
        bolum.Controls.Add(baslik);
        _fotoDugme.Click += (_, _) => FotografSec();
        return bolum;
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
            if (_ilan is null) _ilanlar.Ekle(_kullanici, FormuOku(), _fotograflar);
            else
            {
                var guncel = _ilanlar.Guncelle(_kullanici, _ilan.Id, FormuOku());
                foreach (var cikan in _ilanlar.FotograflariGuncelle(_kullanici, guncel, _fotograflar))
                    FotografDosyalari.Sil(cikan);
            }
            _kaydedildi = true;
            DialogResult = DialogResult.OK;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(this, e.Message, "İlan kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ---------- Fotoğraflar ----------
    private void FotografSec()
    {
        var kalan = Ilan.EnCokFotograf - _fotograflar.Count;
        if (kalan <= 0)
        {
            XtraMessageBox.Show(this, $"Bir ilana en çok {Ilan.EnCokFotograf} fotoğraf eklenebilir.", "Fotoğraf", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var sec = new OpenFileDialog
        {
            Title = "İlan fotoğrafı seç",
            Filter = "Fotoğraflar (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp",
            Multiselect = true
        };
        if (sec.ShowDialog(this) != DialogResult.OK) return;

        var sorunlar = new List<string>();
        foreach (var yol in sec.FileNames.Take(kalan))
        {
            try
            {
                // Kaydetme web sitesiyle aynı kodla yapılır: boyut ve dosya içeriği orada denetlenir.
                var ad = FotografDosyalari.Kaydet(File.ReadAllBytes(yol), Path.GetFileName(yol));
                _fotograflar.Add(ad);
                _yeniDosyalar.Add(ad);
            }
            catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
            {
                sorunlar.Add(e.Message);
            }
        }
        if (sec.FileNames.Length > kalan)
            sorunlar.Add($"En çok {Ilan.EnCokFotograf} fotoğraf olabileceği için {sec.FileNames.Length - kalan} dosya eklenmedi.");
        FotograflariGoster();
        if (sorunlar.Count > 0)
            XtraMessageBox.Show(this, string.Join("\n", sorunlar), "Bazı fotoğraflar eklenmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void FotograflariGoster()
    {
        _fotoSeridi.SuspendLayout();
        foreach (Control c in _fotoSeridi.Controls.Cast<Control>().ToList())
            if (c != _fotoDugme) c.Dispose();
        _fotoSeridi.Controls.Clear();
        for (var i = 0; i < _fotograflar.Count; i++) _fotoSeridi.Controls.Add(Kucuk(_fotograflar[i], i == 0));
        _fotoSeridi.Controls.Add(_fotoDugme);
        _fotoDugme.Enabled = _fotograflar.Count < Ilan.EnCokFotograf;
        _fotoSeridi.ResumeLayout();
    }

    // Tek fotoğrafın küçük resmi: üstünde "Kapak" ya da "Kapak yap", köşesinde kaldır düğmesi.
    private Control Kucuk(string dosya, bool kapak)
    {
        var kutu = new PanelControl { Size = new Size(112, 84), Margin = new System.Windows.Forms.Padding(0, 0, 8, 0), BorderStyle = BorderStyles.Simple };
        var resim = new PictureEdit { Dock = DockStyle.Fill, Image = Onizleme(dosya) };
        resim.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
        resim.Properties.ShowMenu = false;
        resim.Properties.ReadOnly = true;
        resim.Properties.NullText = "Önizleme yok";

        var kaldir = new SimpleButton { Text = "✕", Size = new Size(24, 22), Location = new Point(86, 2) };
        kaldir.ToolTip = "Fotoğrafı kaldır";
        kaldir.Click += (_, _) =>
        {
            _fotograflar.Remove(dosya);
            if (_yeniDosyalar.Remove(dosya)) FotografDosyalari.Sil(dosya);   // henüz kaydedilmemişse hemen sil
            FotograflariGoster();
        };

        var etiket = new LabelControl { Text = kapak ? "Kapak" : "Kapak yap", Location = new Point(4, 64), Cursor = kapak ? Cursors.Default : Cursors.Hand };
        etiket.Appearance.BackColor = kapak ? Gorunum.Mor : Color.FromArgb(200, Color.White);
        etiket.Appearance.ForeColor = kapak ? Color.White : Gorunum.Mor;
        etiket.Appearance.Options.UseBackColor = etiket.Appearance.Options.UseForeColor = true;
        etiket.Padding = new System.Windows.Forms.Padding(4, 1, 4, 1);
        if (!kapak)
            etiket.Click += (_, _) =>
            {
                _fotograflar.Remove(dosya);
                _fotograflar.Insert(0, dosya);
                FotograflariGoster();
            };

        kutu.Controls.Add(kaldir);
        kutu.Controls.Add(etiket);
        kutu.Controls.Add(resim);
        kaldir.BringToFront();
        etiket.BringToFront();
        return kutu;
    }

    // Dosya kilitlenmesin diye bellekten okunur. WEBP'yi Windows'un eski resim kütüphanesi açamayabilir;
    // o zaman önizleme yerine yazı görünür, fotoğraf yine ilana eklenir.
    private static Image? Onizleme(string dosya)
    {
        try
        {
            using var akis = new MemoryStream(File.ReadAllBytes(FotografDosyalari.Yol(dosya)));
            using var asil = Image.FromStream(akis);
            return new Bitmap(asil, Olcek(asil.Size, new Size(220, 160)));
        }
        catch (Exception e) when (e is ArgumentException or IOException or OutOfMemoryException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Size Olcek(Size s, Size kutu)
    {
        var k = Math.Min(1.0, Math.Min((double)kutu.Width / s.Width, (double)kutu.Height / s.Height));
        return new Size(Math.Max(1, (int)(s.Width * k)), Math.Max(1, (int)(s.Height * k)));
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
