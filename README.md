# Anahtar Emlak — Yapay Zekâ Destekli Emlak İlan ve Yönetim Sistemi

**Fırat Üniversitesi · Teknoloji Fakültesi · Yazılım Mühendisliği Bölümü**
**YMH219 – Nesne Tabanlı Programlama · Dönem Projesi (Aralık 2026)**

| | |
|---|---|
| Geliştiren | Emine GÜLMEZ (240541053) |
| Proje yürütücüleri | Dr. Öğr. Üyesi V. Cem BAYDOĞAN · Arş. Gör. Beyzanur DURMUŞ |
| Proje raporu | [docs/Proje-Raporu.pdf](docs/Proje-Raporu.pdf) |
| Dil ve ortam | C# · .NET 9 · Visual Studio 2022 · DevExpress 26.1 · SQLite |

Anahtar Emlak; satılık ve kiralık konut, arsa ve iş yeri ilanlarının yayımlandığı, aranıp karşılaştırıldığı ve bir emlak
ofisince yönetildiği bir C# uygulamasıdır. **Aynı SQLite veritabanını kullanan üç arayüzden** oluşur:

- **Masaüstü yönetim uygulaması** (Windows Forms + DevExpress): danışman ve yöneticiler için
- **Web sitesi** (Blazor + DevExpress Blazor): müşterilerin ilanları gezdiği site ve yönetim paneli
- **Android uygulaması**: web sitesini telefonda açar

Masaüstünde eklenen bir ilan web sitesinde ve telefonda hemen görünür.

![Web sitesi ana sayfası](docs/ekran/web-01-ana-sayfa.jpg)

## İçindekiler

- [Özellikler](#özellikler)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Proje yapısı](#proje-yapısı)
- [Veritabanı](#veritabanı)
- [Nesne tabanlı tasarım](#nesne-tabanlı-tasarım)
- [Yapay zekâ](#yapay-zekâ)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Testler](#testler)
- [Yönerge maddeleri](#yönerge-maddeleri)
- [Bilinen eksikler](#bilinen-eksikler)
- [Yapay zekâ kullanım beyanı](#yapay-zekâ-kullanım-beyanı)
- [Kaynaklar](#kaynaklar)

## Özellikler

### Masaüstü uygulaması (`Emlak.Masaustu`)
- Rol tabanlı giriş: yalnızca danışman ve yönetici girebilir; parolalar PBKDF2 ile özetlenir
- **İlanlar:** DevExpress GridControl ile listeleme, arama, gruplama ve alt toplamlar; ekleme, düzenleme, yayından kaldırma, silme; Excel'e aktarma
- **İlan formu:** DevExpress LayoutControl; kategoriye göre değişen alanlar; DXErrorProvider ile doğrulama; ilan başına en çok 8 fotoğraf ve kapak seçimi
- **Randevular:** listeleme, boş saatlerden yeni randevu, iptal, müşteriye hatırlatma mesajı
- **Kullanıcılar** (yalnızca yönetici): yeni hesap, danışman/müşteri yapma, silme
- **Raporlar (DevExpress XtraReports):** şehre göre gruplu ilan raporu ve güne göre gruplu randevu raporu; önizleme, yazdırma, PDF
- **Grafikler (DevExpress ChartControl):** özet sayılar; kategoriye göre ilanlar, şehre göre ilan sayısı, şehre göre ortalama m² fiyatı
- **Yapay zekâ:** ilan açıklaması yazma, cümleyle arama, fiyat analizi, müşteri mesajı

### Web sitesi (`Emlak.Web`)
- 81 ilin bölgelere göre renklendirildiği Türkiye haritası; ile tıklayınca o ilin ilanları
- **Yapay zekâ ile arama:** "Malatya'da 7 milyon altı satılık ev" gibi bir cümle filtrelere çevrilir
- Kategori, durum, şehir, fiyat ve oda sayısına göre filtreleme
- İlan detayı, fotoğraf galerisi, piyasaya göre m² fiyatı, kredi hesaplama, ilan karşılaştırma, favoriler, randevu alma
- Danışman için ilan ekleme (yapay zekâ ile açıklama, fotoğraf yükleme); yönetici için kontrol paneli ve grafikler (DevExpress Blazor)
- Telefona uyumlu sayfa düzeni ve alt gezinme menüsü

### Android uygulaması (`Emlak.Mobil`)
- Web sitesini WebView ile açar; ilk açılışta bilgisayarın yerel ağdaki adresi girilir

## Ekran görüntüleri

| Web: yapay zekâ ile arama | Web: Türkiye haritası |
|---|---|
| ![](docs/ekran/web-03-yapay-zeka-arama.jpg) | ![](docs/ekran/web-02-harita.jpg) |
| **Web: ilan detayı** | **Web: kredi hesabı ve randevu** |
| ![](docs/ekran/web-04-ilan-detayi.jpg) | ![](docs/ekran/web-05-kredi-randevu.jpg) |
| **Web: ilan karşılaştırma** | **Web: giriş** |
| ![](docs/ekran/web-06-karsilastirma.jpg) | ![](docs/ekran/web-07-giris.jpg) |

| Android: ana sayfa | Android: ilan ekle | Android: yapay zekâ ve fotoğraf | Android: kontrol paneli |
|---|---|---|---|
| ![](docs/ekran/android-01-ana-sayfa.jpg) | ![](docs/ekran/android-03-ilan-ekle.jpg) | ![](docs/ekran/android-04-yapay-zeka-fotograf.jpg) | ![](docs/ekran/android-05-kontrol-paneli.jpg) |

Diğer ekranlar ve masaüstü formları proje raporundadır: [docs/Proje-Raporu.pdf](docs/Proje-Raporu.pdf).

## Proje yapısı

```
EmlakProjesi.sln
├── Emlak.Core       Modeller, servisler, iş kuralları ve yapay zekâ (arayüzden bağımsız)
│   ├── Modeller     Ilan → Konut, Arsa, IsYeri · Kullanici → Musteri, Danisman → Yonetici · Randevu
│   ├── Servisler    IlanServisi, RandevuServisi, KullaniciServisi, IlanFabrikasi, Onbellek<T>, IVeriDeposu
│   ├── YapayZeka    GeminiIstemcisi, YapayZekaGorevi<TGirdi,TSonuc>, AkilliArama, FiyatAnalizi, ...
│   └── Harita       81 il ve Türkiye haritası verisi
├── Emlak.Veri       SqliteDepo (ADO.NET), fotoğraf dosyaları, klasör yolları
├── Emlak.Masaustu   DevExpress WinForms: Formlar, Paneller, Raporlar, Asistan (yapay zekâ pencereleri)
├── Emlak.Web        Blazor web sitesi ve yönetim paneli
├── Emlak.Mobil      Android (WebView)
├── Emlak.Deneme     İş kurallarını sınayan konsol testleri
├── Ornek gorseller  Örnek ilanların temsili resimleri
└── docs             Proje raporu (PDF) ve ekran görüntüleri
```

Katmanlar: **Arayüz** (Masaustu, Web) → **Servisler** → **Modeller** ve **Veri** (`IVeriDeposu` → `SqliteDepo`).
Arayüzler yalnızca Core'daki servisleri çağırır; aynı kural masaüstünde, web'de ve telefonda tekrar yazılmaz.

## Veritabanı

SQLite, beş ilişkili tablo:

| Tablo | Birincil anahtar | İlişki |
|---|---|---|
| `Ilanlar` | `Id` | — |
| `Fotograflar` | `(IlanId, Sira)` | Ilanlar 1 — N |
| `Randevular` | `(IlanId, Zaman)` | Ilanlar 1 — N (aynı saatte ikinci randevu engellenir) |
| `Kullanicilar` | `Id` | — (e-posta tekil) |
| `Favoriler` | `(KullaniciId, IlanId)` | Kullanicilar N — M Ilanlar |

- Sorgular parametrelidir (SQL enjeksiyonuna kapalı); çok tabloyu etkileyen işlemler transaction içinde yapılır.
- Konut, Arsa ve İş Yeri tek `Ilanlar` tablosunda tutulur (tek tablo kalıtımı); `IlanFabrikasi` okurken doğru alt sınıfı üretir.
- Dosya `%LOCALAPPDATA%\AnahtarEmlak\emlak.db` konumunda ilk açılışta oluşur, örnek ilanlarla doldurulur ve GitHub'a yüklenmez.

## Nesne tabanlı tasarım

| İlke | Projede nerede |
|---|---|
| Soyut sınıf ve kalıtım | `Ilan` → `Konut`, `Arsa`, `IsYeri` · `Kullanici` → `Musteri`, `Danisman` → `Yonetici` |
| Çok biçimlilik | `KomisyonHesapla()`: konut %2, imarlı arsa %3, imarsız arsa %4, iş yeri %2,5, kiralıkta bir aylık kira |
| Kapsülleme | `Fiyat { get; private set; }` yalnızca doğrulayan `FiyatGuncelle()` ile değişir; eski fiyatlar `FiyatGecmisi`'nde |
| Arayüzler | `IVeriDeposu` (`SqliteDepo` ve testlerdeki `BellekDeposu`), `IFavorilenebilir`, `IKarsilastirilabilir` |
| Generic yapılar | `Onbellek<T>`, `TabloRaporu<T>`, `TabloPaneli<T>`, `YapayZekaGorevi<TGirdi, TSonuc>` |
| Tasarım desenleri | Fabrika (`IlanFabrikasi`), şablon metot (`YapayZekaGorevi.CalistirAsync`) |
| DevExpress kalıtımı | `TurkceGrid : GridLocalizer`, `KisaForm`, `YapayZekaFormu` |
| Hata yönetimi | `ArgumentException`, `InvalidOperationException`, `UnauthorizedAccessException` → anlaşılır Türkçe mesajlar |

UML (use-case, sınıf, aktivite, sıralama, etkileşim), GANT ve ER diyagramları raporun 2. ve 3. bölümlerindedir.

## Yapay zekâ

Uygulama Google Gemini ile dört işte yapay zekâ kullanır:

| Özellik | Nerede | Ne yapar |
|---|---|---|
| İlan açıklaması | Masaüstü ve web ilan formu | Formdaki bilgilerden 80–150 kelimelik açıklama yazar |
| Cümleyle arama | Web ana sayfası, masaüstü İlanlar | Cümleyi şehir, kategori, fiyat ve oda filtrelerine çevirir; arama kendi veritabanımızda yapılır |
| Fiyat analizi | Masaüstü İlanlar | m² fiyatını benzer ilanlarla C# ile karşılaştırır; model sonucu yorumlar |
| Müşteri mesajı | Masaüstü Randevular | Randevu için hatırlatma metni yazar; danışman kopyalayıp kendisi gönderir |

Mimari: `Emlak.Core/YapayZeka` klasöründe tek bir `GeminiIstemcisi` ve generic soyut `YapayZekaGorevi<TGirdi, TSonuc>` vardır;
her özellik bu sınıftan türer ve yalnızca talimatını, mesajını ve cevabın nasıl okunacağını tanımlar.

- **Sayılar bizden, yorum yapay zekâdan:** ortalama ve "uygun / yüksek" kararı C# ile hesaplanır.
- **Cevap denetlenir:** model JSON döndürür; 81 il dışındaki şehir, bilinmeyen kategori, ters fiyat aralığı düzeltilir.
- **Kişisel veri gönderilmez:** müşteri adı ve telefonu modele gitmez; mesajda `[AD]` yer tutucusu kullanılır.
- **Dayanıklılık:** hızlı model (`gemini-flash-lite-latest`) varsayılandır; sunucu yoğunken (5xx) ya da 25 saniyede cevap gelmezse yedek modelle yeniden denenir.

## Kurulum ve çalıştırma

**Gerekenler:** Windows 10/11, Visual Studio 2022 (17.14+) ya da 2026, .NET 9 SDK, DevExpress 26.1 (deneme ya da lisanslı).
Android için Visual Studio'nun ".NET Multi-platform App UI" iş yükü.

1. Depoyu indirin ve `EmlakProjesi.sln` dosyasını açın.
2. **Masaüstü:** `Emlak.Masaustu`'yu başlangıç projesi yapıp **Ctrl+F5**.
3. **Web sitesi:** `Emlak.Web`'i başlangıç projesi yapıp **Ctrl+F5**, tarayıcıda `http://localhost:5210`.
4. **İlk hesap yönetici olur:** veritabanı boşken web sitesinden ya da masaüstü giriş ekranından açılan ilk hesap yönetici rolünü alır.
   Depoda hiçbir kullanıcı adı veya parola bulunmaz.
5. **Telefon:** `Emlak.Web`'i **Telefon (Wi-Fi)** profiliyle başlatın (bilgisayar yerel ağda `http://<bilgisayarın-IP>:5210` adresinden açılır),
   `Emlak.Mobil`'i Android cihaza yükleyin ve ilk açılışta bilgisayarın IP adresini girin. Telefon ve bilgisayar aynı Wi-Fi ağında olmalıdır.

### Yapay zekâ anahtarı (isteğe bağlı)

Ücretsiz bir Google Gemini anahtarı alın ([aistudio.google.com/apikey](https://aistudio.google.com/apikey)) ve
`GEMINI_API_KEY` ortam değişkenine yazın (masaüstü ve web). Web için alternatif olarak
`Emlak.Web/appsettings.Development.json` içine `"Gemini": { "ApiKey": "..." }` yazılabilir; bu dosya `.gitignore`'dadır.

> API anahtarı, bağlantı bilgileri, veritabanı dosyası ve yüklenen fotoğraflar **depoya yüklenmez** (`.gitignore`).
> Anahtar yoksa uygulama çalışmaya devam eder, yalnızca yapay zekâ düğmeleri kullanılamaz.

## Testler

`Emlak.Deneme` konsol projesi iş kurallarını internete çıkmadan sınar: komisyon kuralları, yetkiler, Türkçe arama,
randevu çakışması, yapay zekâ cevabının denetimi, kişisel verinin modele gitmemesi, yeniden deneme kuralları.
Başlangıç projesi yapıp **Ctrl+F5**; sonunda "Hepsi geçti." yazar.

## Yönerge maddeleri

| Madde | Karşılığı |
|---|---|
| Visual Studio ve C# | C# / .NET 9, Visual Studio 2022 (2026 kurulamadı; çözüm 2026'da da açılır) |
| Windows Forms + DevExpress | `Emlak.Masaustu`: RibbonForm, GridControl, LayoutControl, DXErrorProvider, ChartControl, XtraReports |
| Access dışı veritabanı, ilişkili tablolar | SQLite, 5 tablo, yabancı anahtarlar, bileşik anahtarlar, çoka çok ilişki |
| CRUD | İlan, randevu, kullanıcı (ekle, listele, güncelle, sil) |
| Doğrulama | DXErrorProvider + Core'da ikinci denetim |
| OOP ve katmanlı mimari | Bkz. [Nesne tabanlı tasarım](#nesne-tabanlı-tasarım) |
| Rapor araçları | XtraReports ile önizleme, yazdırma, PDF; Excel'e aktarma |
| Yapay zekâ entegrasyonu | Google Gemini, dört özellik |
| GitHub, README, gizli bilgilerin korunması | Bu depo, `.gitignore`, ortam değişkeni |
| Rapor | [docs/Proje-Raporu.pdf](docs/Proje-Raporu.pdf) |

## Bilinen eksikler

- Kurulum dosyası (setup.exe) yoktur; uygulama Visual Studio ile çalıştırılır.
- Web sitesi yalnızca yerel ağda çalışır, internette yayında değildir.
- Müşteri mesajı yapay zekâ ile yazılır ama SMS / WhatsApp ile otomatik gönderilmez.
- DevExpress deneme sürümüyle geliştirildi: açılışta deneme penceresi çıkar, PDF ve web sayfalarına lisans uyarısı eklenir.

## Yapay zekâ kullanım beyanı

- **Geliştirme sürecinde:** Claude (Anthropic) kod yazımı, hata ayıklama, DevExpress bileşenlerinin kullanımı, diyagramlar ve
  raporun taslaklanmasında yardımcı olarak kullanıldı. Kod derlenip çalıştırılarak ve `Emlak.Deneme` testleriyle denetlendi.
  Yapay zekâ desteğiyle yapılan commit'lerin mesajında `Co-Authored-By: Claude` satırı bulunur.
- **Uygulamanın içinde:** Google Gemini, yukarıdaki dört özellik için kullanılır; ürettiği metinler danışmanın kararını destekler, yerine geçmez.

## Kaynaklar

- [DevExpress WinForms](https://docs.devexpress.com/WindowsForms) · [XtraReports](https://docs.devexpress.com/XtraReports) · [DevExpress Blazor](https://docs.devexpress.com/Blazor)
- [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms) · [Blazor](https://learn.microsoft.com/aspnet/core/blazor) · [Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite)
- [Google Gemini API](https://ai.google.dev/gemini-api/docs)
- Türkiye il sınırları: [tr-geojson](https://github.com/cihadturhan/tr-geojson)
- `Ornek gorseller` klasöründeki resimler örnek ilanlar için çizilmiş temsili resimlerdir, gerçek ilan fotoğrafı değildir.
