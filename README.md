# Anahtar Emlak

Nesne Tabanlı Programlama dersi dönem projesi: C# ve DevExpress ile yapılmış bir emlak ilan ve yönetim sistemi.
Aynı SQLite veritabanını kullanan üç arayüzden oluşur:

- **Masaüstü yönetim uygulaması** (Windows Forms + DevExpress): danışman ve yöneticiler için
- **Web sitesi** (Blazor + DevExpress): müşterilerin ilanları gezdiği site
- **Android uygulaması**: web sitesini telefonda açar

Masaüstünde eklenen bir ilan, web sitesinde de hemen görünür.

## Özellikler

### Masaüstü uygulaması (`Emlak.Masaustu`)
- Rol tabanlı giriş (yalnızca danışman ve yönetici girebilir)
- **İlanlar:** DevExpress GridControl ile listeleme, arama, gruplama ve alt toplamlar; ekleme, düzenleme, yayından kaldırma, silme; fotoğraf ekleme (en çok 8, kapak seçimi); Excel'e aktarma
- **Yapay zekâ (Google Gemini):** ilan açıklaması yazma, doğal dilde arama, fiyat analizi, müşteriye randevu hatırlatma mesajı
- **Randevular:** listeleme, boş saatlerden yeni randevu, iptal
- **Kullanıcılar** (yalnızca yönetici): yeni hesap, danışman/müşteri yapma, silme
- **Raporlar (DevExpress XtraReports):** şehre göre gruplu ilan raporu ve güne göre gruplu randevu raporu; önizleme, yazdırma, PDF
- **Grafik paneli (DevExpress ChartControl):** özet sayılar, kategori, şehir ve m² fiyatı grafikleri
- Girdi doğrulama (DXErrorProvider) ve anlamlı Türkçe hata mesajları

### Web sitesi (`Emlak.Web`)
- 81 ilin bölgelere göre renklendirildiği Türkiye haritası; ile tıklayınca o ilin ilanları
- **Yapay zekâ ile arama:** "Malatya'da 7 milyon altı satılık ev" gibi bir cümle filtrelere çevrilir
- İlan detayında m² fiyatının benzer ilanlarla karşılaştırması
- Kategori, durum, şehir, fiyat ve oda sayısına göre filtreleme
- İlan detayı, fotoğraf galerisi, kredi hesaplama, ilan karşılaştırma, favoriler, randevu alma
- Müşteri, danışman ve yönetici rolleri; yönetici paneli
- Telefona yüklenebilen web uygulaması (PWA)

## Projeler

| Proje | İçerik |
|---|---|
| `Emlak.Core` | Modeller, servisler ve iş kuralları (arayüzden bağımsız) |
| `Emlak.Veri` | SQLite veri deposu (ADO.NET), dosya ve klasör yolları |
| `Emlak.Masaustu` | DevExpress WinForms yönetim uygulaması |
| `Emlak.Web` | Blazor ve DevExpress ile web sitesi |
| `Emlak.Mobil` | Siteyi açan Android uygulaması |
| `Emlak.Deneme` | İş kurallarını sınayan konsol testleri |

## Veritabanı

SQLite, beş ilişkili tablo: `Ilanlar`, `Randevular`, `Fotograflar`, `Kullanicilar`, `Favoriler`.
Sorgular parametrelidir (SQL enjeksiyonuna kapalı), çok tabloyu etkileyen işlemler transaction içinde yapılır.
Veritabanı dosyası `%LOCALAPPDATA%\AnahtarEmlak\emlak.db` konumunda oluşur ve GitHub'a yüklenmez.

## Nesne tabanlı programlama

- **Soyut sınıf ve kalıtım:** `Ilan` → `Konut`, `Arsa`, `IsYeri` · `Kullanici` → `Musteri`, `Danisman` → `Yonetici`
- **Çok biçimlilik:** `KomisyonHesapla()`, `Ozet`, `KarsilastirmaBilgileri()` her ilan türünde farklı çalışır
- **Kapsülleme:** Fiyat yalnızca `FiyatGuncelle()` ile değişir, eski fiyatlar geçmişte tutulur
- **Arayüzler:** `IVeriDeposu` (SqliteDepo ve BellekDeposu uygular), `IFavorilenebilir`, `IKarsilastirilabilir`
- **Generic yapılar:** `Onbellek<T>`, `TabloRaporu<T>`, `TabloPaneli<T>`
- **Fabrika deseni:** `IlanFabrikasi` doğru ilan türünü üretir
- **Katmanlı mimari:** Arayüz → Servisler → Modeller / Veri

## Çalıştırma

1. Visual Studio 2022 (17.14 veya üstü), .NET 9 SDK ve DevExpress 26.1 gerekir.
2. `EmlakProjesi.sln` dosyasını açın.
3. **Masaüstü:** `Emlak.Masaustu`'yu başlangıç projesi yapıp **Ctrl+F5**.
   **Web sitesi:** `Emlak.Web`'i başlangıç projesi yapıp **Ctrl+F5**.
4. İlk açılan hesap yönetici olur (web sitesinden ya da masaüstü giriş ekranından).

### Yapay zekâ (isteğe bağlı)

İlan açıklaması yazma özelliği için ücretsiz bir Google Gemini anahtarı gerekir ([aistudio.google.com/apikey](https://aistudio.google.com/apikey)).
Anahtar **koda ve depoya yazılmaz**; şu yollardan biriyle verilir:

- `GEMINI_API_KEY` ortam değişkeni (masaüstü ve web)
- `Emlak.Web/appsettings.Development.json` içinde `"Gemini": { "ApiKey": "..." }` (bu dosya `.gitignore`'dadır)

Anahtar yoksa uygulama çalışmaya devam eder, yalnızca yapay zekâ ile açıklama yazma kullanılamaz.

### Yapay zekâ mimarisi

`Emlak.Core/YapayZeka` klasöründe tek bir `GeminiIstemcisi` ve generic soyut `YapayZekaGorevi<TGirdi, TSonuc>` sınıfı vardır.
Her özellik (`IlanYazari`, `AkilliArama`, `FiyatYorumcusu`, `MusteriMesajYazari`) bu sınıftan türer ve yalnızca
talimatını, mesajını ve cevabın nasıl okunacağını tanımlar. Sayılar (ör. m² fiyat karşılaştırması) C# ile hesaplanır, model yalnızca yorumlar;
modelin JSON cevabı denetlenir; müşteri adı ve telefonu modele gönderilmez. Google'ın sunucusu yoğunken (5xx) istek
birkaç kez yeniden denenir ve gerekirse daha hafif yedek modele geçilir.

## Yapay zekâ kullanım beyanı

Geliştirme sürecinde Claude (Anthropic) kodlama asistanı olarak kullanıldı. Yapay zekâ desteğiyle yapılan commit'lerin
mesajında `Co-Authored-By: Claude` satırı bulunur. Uygulamanın içinde ise Google Gemini, ilan açıklaması yazmak için kullanılır.

## Notlar

- `Ornek gorseller` klasöründeki görseller örnek ilanlar için çizilmiş temsili resimlerdir, gerçek ilan fotoğrafı değildir.
- Türkiye il sınırları açık kaynaklı [tr-geojson](https://github.com/cihadturhan/tr-geojson) verisinden alınmıştır.
