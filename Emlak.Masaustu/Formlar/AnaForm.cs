using System.IO;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using Emlak.Core.Modeller;
using Emlak.Core.YapayZeka;
using Emlak.Masaustu.Asistan;
using Emlak.Masaustu.Paneller;
using Emlak.Masaustu.Raporlar;
using Emlak.Veri;

namespace Emlak.Masaustu.Formlar;

public class AnaForm : RibbonForm
{
    private readonly Kullanici _kullanici;
    private readonly UygulamaServisleri _servis;
    private readonly RibbonControl _serit = new();
    private readonly BarStaticItem _durum = new();
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private BarButtonItem _duzenle = null!, _sil = null!, _kapat = null!, _randevuIptal = null!,
        _danismanYap = null!, _musteriYap = null!, _kullaniciSil = null!, _fiyatAnalizi = null!, _mesajYaz = null!;

    // Yapay zekâ ile arama yapıldıysa tablo bu filtreyle süzülür; üstteki şerit neyin arandığını gösterir.
    private AkilliAramaSonucu? _aiFiltre;
    private readonly Panel _ilanSayfasi = new() { Dock = DockStyle.Fill };
    private readonly PanelControl _aiSerit = new() { Dock = DockStyle.Top, Height = 44, Visible = false };
    private readonly LabelControl _aiYazi = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
    private readonly AsistanPaneli _asistanPaneli;

    // Şeritte seçilen sayfaya göre ortada gösterilen içerik.
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill };
    private readonly RandevuPaneli _randevuPaneli;
    private readonly KullaniciPaneli _kullaniciPaneli;
    private readonly GrafikPaneli _grafikPaneli;
    private readonly Dictionary<RibbonPage, Control> _sayfaIcerikleri = [];

    public AnaForm(Kullanici kullanici, UygulamaServisleri servis)
    {
        _kullanici = kullanici;
        _servis = servis;
        _gorunum = new GridView(_tablo);
        _tablo.MainView = _gorunum;
        _randevuPaneli = new RandevuPaneli(servis.Randevular) { Dock = DockStyle.Fill };
        _kullaniciPaneli = new KullaniciPaneli(servis.Kullanicilar) { Dock = DockStyle.Fill };
        _grafikPaneli = new GrafikPaneli(servis.Ilanlar, servis.Randevular) { Dock = DockStyle.Fill };
        _asistanPaneli = new AsistanPaneli(servis.Asistan.Portfoy, servis.Ilanlar, servis.Randevular) { Dock = DockStyle.Fill };
        _randevuPaneli.SecimDegisti += (_, _) => DugmeleriGuncelle();
        _kullaniciPaneli.SecimDegisti += (_, _) => DugmeleriGuncelle();

        Text = "Anahtar Emlak — Yönetim";
        Icon = Gorunum.Ikon();
        Size = new Size(1320, 820);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;   // grafikler ve tablolar geniş ekranda rahat okunsun

        TabloyuKur();
        AiSeridiniKur();
        _ilanSayfasi.Controls.AddRange([_tablo, _aiSerit]);
        _tablo.BringToFront();
        _icerik.Controls.AddRange([_ilanSayfasi, _randevuPaneli, _kullaniciPaneli, _grafikPaneli, _asistanPaneli]);
        SeritiKur();
        Controls.Add(_icerik);
        Controls.Add(_serit);
        SayfayiGoster();
        Activated += (_, _) => Yenile();   // web sitesinde yapılan değişiklikler pencereye dönünce görünsün
    }

    // ---------- Şerit menü (Ribbon) ----------
    private void SeritiKur()
    {
        _serit.ShowApplicationButton = DefaultBoolean.False;
        _serit.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
        _serit.ShowToolbarCustomizeItem = false;
        _serit.ShowPageHeadersMode = ShowPageHeadersMode.Show;
        Ribbon = _serit;

        var ilanlar = new RibbonPage("İlanlar");
        var islemler = new RibbonPageGroup("İlan işlemleri") { AllowTextClipping = false };
        islemler.ItemLinks.Add(Dugme("Yeni ilan", "add", (_, _) => YeniIlan()));
        _duzenle = Dugme("Düzenle", "edit", (_, _) => SeciliyiDuzenle());
        _kapat = Dugme("Yayından kaldır", "hide", (_, _) => SeciliyiKapat());
        _sil = Dugme("Sil", "delete", (_, _) => SeciliyiSil());
        islemler.ItemLinks.AddRange([_duzenle, _kapat, _sil]);

        var gorunum = new RibbonPageGroup("Görünüm") { AllowTextClipping = false };
        gorunum.ItemLinks.Add(Dugme("Yenile", "refresh", (_, _) => Yenile()));
        gorunum.ItemLinks.Add(Dugme("Excel'e aktar", "exporttoxlsx", (_, _) => ExceleAktar()));
        var ilanYz = new RibbonPageGroup("Yapay zekâ") { AllowTextClipping = false };
        ilanYz.ItemLinks.Add(Dugme("Yapay zekâ ile ara", "wizard", (_, _) => AkilliAra()));
        _fiyatAnalizi = Dugme("Fiyat analizi", "currency", (_, _) => FiyatAnalizi());
        ilanYz.ItemLinks.Add(_fiyatAnalizi);
        ilanlar.Groups.AddRange([islemler, ilanYz, gorunum]);
        _serit.Pages.Add(ilanlar);
        _sayfaIcerikleri[ilanlar] = _ilanSayfasi;

        // Randevular: telefonla gelen talepler için randevu açma ve iptal.
        var randevular = new RibbonPage("Randevular");
        var randevuIslem = new RibbonPageGroup("Randevu işlemleri") { AllowTextClipping = false };
        randevuIslem.ItemLinks.Add(Dugme("Yeni randevu", "add", (_, _) => YeniRandevu()));
        _randevuIptal = Dugme("İptal et", "cancel", (_, _) => RandevuIptal());
        _mesajYaz = Dugme("Müşteriye mesaj yaz", "mail", (_, _) => MusteriyeMesaj());
        randevuIslem.ItemLinks.AddRange([_randevuIptal, _mesajYaz]);
        var randevuRapor = new RibbonPageGroup("Rapor") { AllowTextClipping = false };
        randevuRapor.ItemLinks.Add(Dugme("Randevu raporu", "preview", (_, _) => RaporGoster(RandevuRaporuHazirla())));
        randevuRapor.ItemLinks.Add(Dugme("PDF olarak kaydet", "exporttopdf", (_, _) => PdfKaydet(RandevuRaporuHazirla(), "Randevular")));
        randevular.Groups.AddRange([randevuIslem, randevuRapor]);
        _serit.Pages.Add(randevular);
        _sayfaIcerikleri[randevular] = _randevuPaneli;

        // Kullanıcılar: yalnızca yönetici hesap açar, rol değiştirir, siler.
        if (_kullanici.PaneliGorebilir)
        {
            var kullanicilar = new RibbonPage("Kullanıcılar");
            var hesap = new RibbonPageGroup("Hesap işlemleri") { AllowTextClipping = false };
            hesap.ItemLinks.Add(Dugme("Yeni kullanıcı", "newcontact", (_, _) => YeniKullanici()));
            _danismanYap = Dugme("Danışman yap", "customer", (_, _) => RolVer("Danışman"));
            _musteriYap = Dugme("Müşteri yap", "usergroup", (_, _) => RolVer("Müşteri"));
            _kullaniciSil = Dugme("Hesabı sil", "delete", (_, _) => KullaniciSil());
            hesap.ItemLinks.AddRange([_danismanYap, _musteriYap, _kullaniciSil]);
            kullanicilar.Groups.Add(hesap);
            _serit.Pages.Add(kullanicilar);
            _sayfaIcerikleri[kullanicilar] = _kullaniciPaneli;
        }
        else
        {
            _danismanYap = _musteriYap = _kullaniciSil = new BarButtonItem();   // görünmez, yalnızca boş kalmasın diye
        }

        // Raporlar ve grafikler: DevExpress XtraReports ve ChartControl.
        var raporlar = new RibbonPage("Raporlar ve grafikler");
        var ilanRapor = new RibbonPageGroup("İlan raporu") { AllowTextClipping = false };
        ilanRapor.ItemLinks.Add(Dugme("Önizle ve yazdır", "preview", (_, _) => RaporGoster(IlanRaporuHazirla())));
        ilanRapor.ItemLinks.Add(Dugme("PDF olarak kaydet", "exporttopdf", (_, _) => PdfKaydet(IlanRaporuHazirla(), "Ilanlar")));
        var grafik = new RibbonPageGroup("Grafikler") { AllowTextClipping = false };
        grafik.ItemLinks.Add(Dugme("Grafikleri yenile", "chart", (_, _) => Yenile()));
        raporlar.Groups.AddRange([ilanRapor, grafik]);
        _serit.Pages.Add(raporlar);
        _sayfaIcerikleri[raporlar] = _grafikPaneli;

        // Yapay zekâ asistanı: ofisin verileri hakkında soru-cevap.
        var asistan = new RibbonPage("Yapay zekâ asistanı");
        var asistanGrup = new RibbonPageGroup("Asistan") { AllowTextClipping = false };
        asistanGrup.ItemLinks.Add(Dugme("Verilerimle ilgili soru sor", "question", (_, _) => _asistanPaneli.Focus()));
        asistan.Groups.Add(asistanGrup);
        _serit.Pages.Add(asistan);
        _sayfaIcerikleri[asistan] = _asistanPaneli;

        _serit.SelectedPageChanged += (_, _) => SayfayiGoster();


        var durumCubugu = new RibbonStatusBar { Ribbon = _serit };
        durumCubugu.ItemLinks.Add(_durum);
        var kim = new BarStaticItem { Caption = $"{_kullanici.AdSoyad} ({_kullanici.Rol})", Alignment = BarItemLinkAlignment.Right };
        _serit.Items.AddRange([_durum, kim]);
        durumCubugu.ItemLinks.Add(kim);
        StatusBar = durumCubugu;
        Controls.Add(durumCubugu);
    }

    private BarButtonItem Dugme(string baslik, string simge, ItemClickEventHandler tiklaninca)
    {
        var d = new BarButtonItem(_serit.Manager, baslik) { RibbonStyle = RibbonItemStyles.Large };
        d.ImageOptions.ImageUri.Uri = simge;   // DevExpress'in hazır simge kütüphanesinden
        d.ItemClick += tiklaninca;
        return d;
    }

    // ---------- İlan tablosu (GridControl) ----------
    private void TabloyuKur()
    {
        var g = _gorunum;
        g.OptionsBehavior.Editable = false;
        g.OptionsFind.AlwaysVisible = true;
        g.OptionsFind.FindNullPrompt = "İlanlarda ara...";
        g.OptionsView.ShowGroupPanel = true;
        g.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        g.OptionsView.ShowFooter = true;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.OptionsView.ColumnAutoWidth = false;
        g.RowHeight = 30;

        Kolon(nameof(IlanSatiri.No), "No", 50);
        var baslik = Kolon(nameof(IlanSatiri.Baslik), "Başlık", 250);
        baslik.Summary.Add(SummaryItemType.Count, nameof(IlanSatiri.Baslik), "{0} ilan");
        Kolon(nameof(IlanSatiri.Kategori), "Kategori", 90);
        Kolon(nameof(IlanSatiri.Tur), "Durum", 80);
        Kolon(nameof(IlanSatiri.Sehir), "Şehir", 100);
        Kolon(nameof(IlanSatiri.Ilce), "İlçe", 100);
        var fiyat = Kolon(nameof(IlanSatiri.Fiyat), "Fiyat (TL)", 120, "N0");
        fiyat.Summary.Add(SummaryItemType.Average, nameof(IlanSatiri.Fiyat), "Ort. {0:N0}");
        Kolon(nameof(IlanSatiri.MetreKare), "m²", 70, "N0");
        Kolon(nameof(IlanSatiri.MetreKareFiyati), "m² fiyatı", 100, "N0");
        Kolon(nameof(IlanSatiri.Ozet), "Özet", 220);
        var komisyon = Kolon(nameof(IlanSatiri.Komisyon), "Komisyon (TL)", 150, "N0");
        komisyon.Summary.Add(SummaryItemType.Sum, nameof(IlanSatiri.Komisyon), "Toplam {0:N0}");
        Kolon(nameof(IlanSatiri.Fotograf), "Foto", 50);
        Kolon(nameof(IlanSatiri.Durum), "Yayın", 80);

        // Yayından kalkmış ilanlar soluk görünsün.
        g.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && g.GetRow(e.RowHandle) is IlanSatiri { Ilan.Durum: IlanDurumu.Kapandi })
                e.Appearance.ForeColor = Color.Gray;
        };
        g.FocusedRowChanged += (_, _) => DugmeleriGuncelle();
        g.DoubleClick += (_, _) =>
        {
            var nokta = g.GridControl.PointToClient(MousePosition);
            if (g.CalcHitInfo(nokta).InRow) SeciliyiDuzenle();
        };
    }

    private DevExpress.XtraGrid.Columns.GridColumn Kolon(string alan, string baslik, int genislik, string? bicim = null)
    {
        var c = _gorunum.Columns.AddVisible(alan, baslik);
        c.Width = genislik;
        if (bicim is not null)
        {
            c.DisplayFormat.FormatType = FormatType.Numeric;
            c.DisplayFormat.FormatString = bicim;
        }
        return c;
    }

    // ---------- İşlemler ----------
    private void Yenile()
    {
        int? secili = Secili?.Id;
        var ilanlar = _aiFiltre is { } yz ? _servis.Ilanlar.Ara(yz.Filtre) : _servis.Ilanlar.Tumu;
        _tablo.DataSource = ilanlar.Select(i => new IlanSatiri(i)).ToList();
        if (secili is not null)
        {
            int satir = _gorunum.LocateByValue(nameof(IlanSatiri.No), secili.Value);
            if (satir >= 0) _gorunum.FocusedRowHandle = satir;
        }
        _randevuPaneli.Yenile();
        if (_kullanici.PaneliGorebilir) _kullaniciPaneli.Yenile();
        _grafikPaneli.Yenile();
        var tumu = _servis.Ilanlar.Tumu;
        _durum.Caption = $"{tumu.Count(i => i.Durum == IlanDurumu.Yayinda)} yayında · {tumu.Count(i => i.Durum == IlanDurumu.Kapandi)} kapalı";
        DugmeleriGuncelle();
    }

    private Ilan? Secili => (_gorunum.GetFocusedRow() as IlanSatiri)?.Ilan;

    private void DugmeleriGuncelle()
    {
        var ilan = Secili;
        _duzenle.Enabled = ilan is not null;
        _sil.Enabled = ilan is not null && _kullanici.PaneliGorebilir;
        _kapat.Enabled = ilan is { Durum: IlanDurumu.Yayinda } && _kullanici.PaneliGorebilir;
        _randevuIptal.Enabled = _randevuPaneli.Secili is { Yaklasan: true };
        _mesajYaz.Enabled = _randevuPaneli.Secili is { Yaklasan: true };
        _fiyatAnalizi.Enabled = ilan is not null;
        var hesap = _kullaniciPaneli.Secili?.Kullanici;
        bool degistirilebilir = hesap is not null && hesap is not Yonetici;   // yönetici hesabına dokunulmaz
        _danismanYap.Enabled = degistirilebilir && hesap is not Danisman;
        _musteriYap.Enabled = degistirilebilir && hesap is Danisman;
        _kullaniciSil.Enabled = degistirilebilir;
    }

    private void SayfayiGoster()
    {
        var goster = _serit.SelectedPage is { } sayfa && _sayfaIcerikleri.TryGetValue(sayfa, out var c) ? c : _ilanSayfasi;
        foreach (Control c2 in _icerik.Controls) c2.Visible = c2 == goster;
    }

    // ---------- Yapay zekâ ----------
    private void AiSeridiniKur()
    {
        _aiSerit.Appearance.BackColor = Color.FromArgb(240, 238, 255);
        _aiSerit.Appearance.Options.UseBackColor = true;
        _aiSerit.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _aiSerit.Padding = new Padding(16, 8, 16, 8);
        _aiYazi.Appearance.Font = new Font("Segoe UI", 10.5f);
        _aiYazi.Appearance.ForeColor = Gorunum.Lacivert;
        _aiYazi.Appearance.Options.UseFont = _aiYazi.Appearance.Options.UseForeColor = true;
        var temizle = new SimpleButton { Text = "Filtreyi kaldır", Dock = DockStyle.Right, Width = 130 };
        temizle.ImageOptions.ImageUri.Uri = "clearfilter";
        temizle.Click += (_, _) =>
        {
            _aiFiltre = null;
            _aiSerit.Visible = false;
            Yenile();
        };
        _aiSerit.Controls.AddRange([_aiYazi, temizle]);
        _aiYazi.BringToFront();
    }

    private bool YapayZekaHazir()
    {
        if (_servis.Asistan.Hazir) return true;
        XtraMessageBox.Show(this, _servis.Asistan.HazirDegilMesaji, "Yapay zekâ kapalı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    private void AkilliAra()
    {
        if (!YapayZekaHazir()) return;
        using var form = new AkilliAramaFormu(_servis.Asistan.Arama);
        if (form.ShowDialog(this) != DialogResult.OK || form.Sonuc is not { } sonuc) return;
        _aiFiltre = sonuc;
        Yenile();
        _aiYazi.Text = $"<b>Yapay zekâ ile arama:</b> {System.Net.WebUtility.HtmlEncode(sonuc.Ozet)}   ·   {_gorunum.DataRowCount} yayındaki ilan bulundu";
        _aiSerit.Visible = true;
    }

    private void FiyatAnalizi()
    {
        if (Secili is not { } ilan || !YapayZekaHazir()) return;
        using var form = new FiyatAnaliziFormu(_servis.Asistan.FiyatYorumcusu, ilan, _servis.Ilanlar.Tumu);
        form.ShowDialog(this);
    }

    private void MusteriyeMesaj()
    {
        if (_randevuPaneli.Secili is not { } r || !YapayZekaHazir()) return;
        using var form = new MusteriMesajiFormu(_servis.Asistan.MesajYazari, r.Randevu);
        form.ShowDialog(this);
    }

    // ---------- Randevular ----------
    private void YeniRandevu()
    {
        using var form = new RandevuFormu(_servis.Ilanlar, _servis.Randevular, Secili);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void RandevuIptal()
    {
        if (_randevuPaneli.Secili is not { } r) return;
        if (Sor($"{r.AdSoyad} adlı kişinin {r.Zaman:dd.MM.yyyy HH:mm} randevusu iptal edilsin mi?\n\nİlan: {r.Ilan}",
                "Randevuyu iptal et", MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Dene(() => _servis.Randevular.Iptal(_kullanici, r.Randevu));
    }

    // ---------- Kullanıcılar ----------
    private void YeniKullanici()
    {
        using var form = new KullaniciFormu(_kullanici, _servis.Kullanicilar);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void RolVer(string rol)
    {
        if (_kullaniciPaneli.Secili is not { } k) return;
        if (Sor($"{k.AdSoyad} ({k.Eposta}) artık {rol} olsun mu?", "Rol değiştir") != DialogResult.Yes) return;
        Dene(() => _servis.Kullanicilar.RolDegistir(_kullanici, k.No, rol));
    }

    private void KullaniciSil()
    {
        if (_kullaniciPaneli.Secili is not { } k) return;
        if (Sor($"{k.AdSoyad} ({k.Eposta}) hesabı kalıcı olarak silinsin mi?\n\nFavorileri de silinir. Bu işlem geri alınamaz.",
                "Hesabı sil", MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Dene(() => _servis.Kullanicilar.Sil(_kullanici, k.No));
    }

    // ---------- Raporlar (DevExpress XtraReports) ----------
    // Rapor, tabloda o an görünen satırlardan hazırlanır: arama ya da süzme yapıldıysa rapora da yansır.
    private XtraReport IlanRaporuHazirla()
    {
        var satirlar = Enumerable.Range(0, _gorunum.DataRowCount).Select(i => _gorunum.GetRow(i)).OfType<IlanSatiri>()
            .OrderBy(s => s.Sehir).ThenBy(s => s.Fiyat).ToList();
        return new IlanRaporu().Hazirla(satirlar, _kullanici.AdSoyad);
    }

    private XtraReport RandevuRaporuHazirla() =>
        new RandevuRaporu().Hazirla(_randevuPaneli.GorunenSatirlar().OrderBy(s => s.Zaman).ToList(), _kullanici.AdSoyad);

    private void RaporGoster(XtraReport rapor)
    {
        using var arac = new ReportPrintTool(rapor);
        arac.ShowRibbonPreviewDialog();   // önizleme penceresinden yazdırılabilir, PDF/Excel/Word'e aktarılabilir
    }

    private void PdfKaydet(XtraReport rapor, string ad)
    {
        using var kaydet = new SaveFileDialog
        {
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            FileName = $"{ad}_{DateTime.Now:yyyy-MM-dd}.pdf"
        };
        if (kaydet.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            rapor.ExportToPdf(kaydet.FileName);
            if (Sor("PDF kaydedildi. Şimdi açılsın mı?", "PDF olarak kaydet", MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(kaydet.FileName) { UseShellExecute = true });
        }
        catch (IOException e)
        {
            XtraMessageBox.Show(this, $"Dosya kaydedilemedi. PDF başka bir programda açıksa kapatıp tekrar dene.\n\n{e.Message}",
                "PDF olarak kaydet", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void YeniIlan()
    {
        using var form = new IlanDuzenleFormu(_kullanici, _servis.Ilanlar, _servis.Yazari, null);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void SeciliyiDuzenle()
    {
        if (Secili is not { } ilan) return;
        using var form = new IlanDuzenleFormu(_kullanici, _servis.Ilanlar, _servis.Yazari, ilan);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void SeciliyiKapat()
    {
        if (Secili is not { } ilan) return;
        if (Sor($"\"{ilan.Baslik}\" yayından kaldırılsın mı? İlan silinmez, sitede görünmez olur.", "Yayından kaldır") != DialogResult.Yes) return;
        Dene(() => _servis.Ilanlar.Kapat(_kullanici, ilan));
    }

    private void SeciliyiSil()
    {
        if (Secili is not { } ilan) return;
        if (Sor($"\"{ilan.Baslik}\" kalıcı olarak silinsin mi?\n\nİlana ait randevular, favoriler ve fotoğraflar da silinir. Bu işlem geri alınamaz.",
                "İlanı sil", MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Dene(() =>
        {
            foreach (var dosya in _servis.Ilanlar.Sil(_kullanici, ilan.Id)) FotografDosyalari.Sil(dosya);
        });
    }

    private void ExceleAktar()
    {
        using var kaydet = new SaveFileDialog
        {
            Filter = "Excel dosyası (*.xlsx)|*.xlsx",
            FileName = $"Ilanlar_{DateTime.Now:yyyy-MM-dd}.xlsx"
        };
        if (kaydet.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _tablo.ExportToXlsx(kaydet.FileName);   // tablo nasıl süzülmüş ve gruplanmışsa öyle aktarılır
            XtraMessageBox.Show(this, "Excel dosyası kaydedildi.", "Excel'e aktar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (IOException e)
        {
            XtraMessageBox.Show(this, $"Dosya kaydedilemedi. Excel'de açıksa kapatıp tekrar dene.\n\n{e.Message}", "Excel'e aktar",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Servislerin kural hatalarını kullanıcıya anlaşılır bir mesajla gösterir.
    private void Dene(Action islem)
    {
        try
        {
            islem();
        }
        catch (Exception e) when (e is InvalidOperationException or UnauthorizedAccessException or ArgumentException)
        {
            XtraMessageBox.Show(this, e.Message, "İşlem yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        Yenile();
    }

    private DialogResult Sor(string soru, string baslik, MessageBoxIcon simge = MessageBoxIcon.Question) =>
        XtraMessageBox.Show(this, soru, baslik, MessageBoxButtons.YesNo, simge, MessageBoxDefaultButton.Button2);
}
