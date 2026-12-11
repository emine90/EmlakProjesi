# Anahtar Emlak

Nesne tabanlı programlama dersi projesi: C#, Blazor ve DevExpress ile yapılmış bir emlak sitesi ve Android uygulaması.

## Özellikler
- 81 ilin bölgelere göre renklendirildiği Türkiye haritası; ile tıklayınca yakınlaşır ve ilanları gösterir
- Kategori, durum, şehir, fiyat ve oda sayısına göre filtreleme
- İlan detayı, fotoğraf galerisi, kredi hesaplama, ilan karşılaştırma ve favoriler
- Ev gezmek için randevu alma
- E-posta ve şifreyle giriş; müşteri, danışman ve yönetici rolleri
- Danışmanlar için haritadan konum seçerek ilan verme ve fotoğraf yükleme
- Yönetici paneli: grafikler, ilan ve kullanıcı yönetimi
- SQLite veritabanı
- Telefona yüklenebilen web uygulaması (PWA) ve Android uygulaması

## Projeler
| Proje | İçerik |
|---|---|
| `Emlak.Core` | Sınıflar ve iş kuralları (soyut `Ilan`, `Konut`, `Arsa`, `IsYeri`, kullanıcı rolleri, servisler) |
| `Emlak.Deneme` | Sınıfları deneyen konsol programı |
| `Emlak.Web` | Blazor ve DevExpress ile web sitesi |
| `Emlak.Mobil` | Siteyi açan Android uygulaması |

## Nesne tabanlı programlama
- **Soyutlama ve kalıtım:** `Ilan` soyut sınıfından `Konut`, `Arsa` ve `IsYeri` türer; `Yonetici`, `Danisman`'dan türer.
- **Çok biçimlilik:** `KomisyonHesapla()` ve `KarsilastirmaBilgileri()` her ilan türünde farklı çalışır.
- **Kapsülleme:** Fiyat ve fotoğraflar yalnızca kurallı metotlarla değişir.
- **Arayüzler:** `IFavorilenebilir`, `IKarsilastirilabilir`, `IVeriDeposu`.
- **Fabrika deseni:** `IlanFabrikasi` doğru ilan türünü üretir.

## Çalıştırma
1. Visual Studio 2022 (17.14 veya üstü) ve DevExpress 26.1 gerekir.
2. `EmlakProjesi.sln` dosyasını açın, `Emlak.Web`'i başlangıç projesi yapıp **Ctrl+F5**'e basın.
3. İlk açılan hesap yönetici olur.

`Ornek gorseller` klasöründeki görseller örnek ilanlar için çizilmiş temsili resimlerdir.
