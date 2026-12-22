using Emlak.Core.Modeller;
using Emlak.Core.Servisler;
using Emlak.Core.YapayZeka;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var servis = OrnekVeri.Olustur(new BellekDeposu());

Console.WriteLine("ÇOK BİÇİMLİLİK: aynı metot, türe göre farklı komisyon\n");
foreach (Ilan ilan in servis.Tumu)
    Console.WriteLine($"{ilan}\n    {ilan.Ozet} | komisyon: {ilan.KomisyonHesapla():N0} TL");

Console.WriteLine("\nKONTROLLER");
var musteri = new Musteri(2, "Ayşe", "a@ornek.test");
int hata = 0;
void Kontrol(string ad, bool dogru) { if (!dogru) hata++; Console.WriteLine($"  {(dogru ? "TAMAM" : "HATA ")}  {ad}"); }
bool Firlatir<T>(Action a) where T : Exception { try { a(); return false; } catch (T) { return true; } }

Kontrol("Negatif fiyat reddedilir", Firlatir<ArgumentOutOfRangeException>(() => servis.Tumu[0].FiyatGuncelle(-5)));
Kontrol("Müşteri ilan ekleyemez", Firlatir<UnauthorizedAccessException>(() => servis.Ekle(musteri, servis.Tumu[0])));
Kontrol("Aynı ilan iki kez eklenemez", Firlatir<InvalidOperationException>(() => servis.Ekle(new Danisman(3, "D", "d"), servis.Tumu[0])));
Kontrol("Türkçe arama: 'izmir' İzmir'i bulur", servis.Ara(new() { Arama = "izmir" }).Count == 1);
Kontrol("3+ oda filtresi yalnızca konut getirir", servis.Ara(new() { EnAzOda = 3 }).Select(i => i.Id).SequenceEqual([3, 5, 1]));
Kontrol("Malatya satılık, en çok 4 milyon", servis.Ara(new() { Sehir = "Malatya", Tur = IlanTuru.Satilik, EnCokFiyat = 4_000_000 }).Count == 2);
Kontrol("Konut komisyonu %2", servis.Tumu[0].KomisyonHesapla() == 190_000);
Kontrol("İmarsız arsa komisyonu %4", servis.Tumu[6].KomisyonHesapla() == 76_000);
Kontrol("Kiralıkta komisyon bir kira", servis.Tumu[1].KomisyonHesapla() == 32_000);
Kontrol("Favori ekle, sonra çıkar", musteri.FavoriDegistir(servis.Tumu[0]) && !musteri.FavoriDegistir(servis.Tumu[0]) && musteri.Favoriler.Count == 0);
Kontrol("Kredi: 100.000 TL, %1, 12 ay = 8.884,88", KrediHesaplayici.Hesapla(100_000, 1, 12).AylikTaksit == 8884.88m);
servis.Tumu[0].FiyatGuncelle(9_000_000);
Kontrol("Fiyat geçmişi tutulur", servis.Tumu[0].FiyatGecmisi.Count == 2);
servis.Tumu[0].Kapat();
Kontrol("Kapanan ilan aramada çıkmaz", servis.Ara(new()).Count == 8);

var randevular = new RandevuServisi(new BellekDeposu(), servis);
var yarin = DateTime.Today.AddDays(1).AddHours(10);
randevular.Al(new Randevu(servis.Tumu[1], "Ayşe", "0555 000 00 00", yarin));
Kontrol("Aynı saate ikinci randevu alınamaz", Firlatir<InvalidOperationException>(() => randevular.Al(new Randevu(servis.Tumu[1], "Ali", "0555 000 00 01", yarin))));
Kontrol("Dolu saat listeden düşer", randevular.BosSaatler(servis.Tumu[1], yarin).Count == 8);
Kontrol("Başka ilanın saatleri boş kalır", randevular.BosSaatler(servis.Tumu[2], yarin).Count == 9);
Kontrol("Geçmişe randevu alınamaz", Firlatir<ArgumentException>(() => new Randevu(servis.Tumu[1], "Ali", "0555 000 00 01", DateTime.Now.AddDays(-1))));
Kontrol("Kapalı ilana randevu alınamaz", Firlatir<InvalidOperationException>(() => randevular.Al(new Randevu(servis.Tumu[0], "Ali", "0555 000 00 01", yarin))));
var danisman = new Danisman(5, "D", "d");
var yeni = servis.Ekle(danisman, new IlanFormu { Kategori = "Arsa", Baslik = "Deneme", Fiyat = 1000, MetreKare = 10, Imarli = true });
Kontrol("Fabrika doğru türü üretir", yeni is Arsa { Imarli: true, Id: 10 });
Kontrol("Müşteri formla da ilan ekleyemez", Firlatir<UnauthorizedAccessException>(() => servis.Ekle(musteri, new IlanFormu())));
Kontrol("Danışman ilan kapatamaz", Firlatir<UnauthorizedAccessException>(() => servis.Kapat(danisman, yeni)));
var kucuk = servis.Ekle(danisman, new IlanFormu { Kategori = "Arsa", Baslik = "Küçük harf", Fiyat = 1000, MetreKare = 10, Sehir = " malatya ", Ilce = "YEŞİLYURT" });
Kontrol("'malatya' Malatya filtresinde çıkar", servis.Ara(new() { Sehir = "Malatya" }).Contains(kucuk) && kucuk.Ilce == "Yeşilyurt");
Kontrol("81 il, hepsi yazım kuralına uygun", Sehirler.Tumu.Length == 81 && Sehirler.Tumu.Distinct().Count() == 81
    && Sehirler.Tumu.All(s => servis.Ekle(danisman, new IlanFormu { Kategori = "Arsa", Baslik = "x", Fiyat = 1, MetreKare = 1, Sehir = s }).Sehir == s));
var kullanicilar = new KullaniciServisi(new BellekDeposu());
var ilk = kullanicilar.Kaydol("Birinci", "Bir@Ornek.test", "deneme-sifre-1");
var ikinci = kullanicilar.Kaydol("İkinci", "iki@ornek.test", "deneme-sifre-2");
Kontrol("İlk hesap yönetici, ikincisi müşteri olur", ilk is Yonetici && ikinci is Musteri);
Kontrol("Doğru şifreyle girilir", kullanicilar.Giris("bir@ornek.test ", "deneme-sifre-1") is Yonetici);
Kontrol("Yanlış şifreyle girilmez", kullanicilar.Giris("bir@ornek.test", "yanlis-sifre") is null);
Kontrol("Aynı e-posta ikinci kez kaydolamaz", Firlatir<ArgumentException>(() => kullanicilar.Kaydol("X", "BIR@ornek.test", "deneme-sifre-3")));
Kontrol("Kısa şifre reddedilir", Firlatir<ArgumentException>(() => kullanicilar.Kaydol("X", "x@ornek.test", "123")));
Kontrol("Müşteri rol değiştiremez", Firlatir<UnauthorizedAccessException>(() => kullanicilar.RolDegistir(ikinci, 2, "Danışman")));
kullanicilar.RolDegistir(ilk, 2, "Danışman");
Kontrol("Yönetici danışman atar", kullanicilar.Bul(2) is Danisman);
var fotolu = servis.Ekle(danisman, new IlanFormu { Kategori = "Arsa", Baslik = "Fotolu", Fiyat = 1, MetreKare = 1, Sehir = "Van" }, ["a.jpg", "b.png"]);
Kontrol("Fotoğraflar sırasıyla eklenir", fotolu.Fotograflar.SequenceEqual(["a.jpg", "b.png"]));
Kontrol("8'den fazla fotoğraf eklenemez", Firlatir<InvalidOperationException>(() =>
    servis.Ekle(danisman, new IlanFormu { Kategori = "Arsa", Baslik = "x", Fiyat = 1, MetreKare = 1, Sehir = "Van" }, Enumerable.Range(0, 9).Select(i => $"{i}.jpg").ToList())));
var cikan = servis.FotograflariGuncelle(danisman, fotolu, ["b.png", "c.webp"]);
Kontrol("Fotoğraflar sonradan düzenlenir", fotolu.Fotograflar.SequenceEqual(["b.png", "c.webp"]) && cikan.SequenceEqual(["a.jpg"]));
Kontrol("Müşteri fotoğraf düzenleyemez", Firlatir<UnauthorizedAccessException>(() => servis.FotograflariGuncelle(musteri, fotolu, [])));
var duzenlenen = servis.Guncelle(danisman, fotolu.Id, new IlanFormu { Kategori = "Konut", Baslik = "Artık konut", Fiyat = 5, MetreKare = 50, Sehir = "Van", Ilce = "Tuşba", OdaSayisi = 2 });
Kontrol("Güncellemede tür değişir, numara ve fotoğraflar kalır", duzenlenen is Konut { Id: var gid } && gid == fotolu.Id && duzenlenen.Fotograflar.SequenceEqual(["b.png", "c.webp"]) && servis.Bul(fotolu.Id) == duzenlenen);
Kontrol("Hatalı güncelleme reddedilir", Firlatir<ArgumentOutOfRangeException>(() => servis.Guncelle(danisman, fotolu.Id, new IlanFormu { Kategori = "Konut", Baslik = "x", Fiyat = 5, MetreKare = 0 })));
Kontrol("Danışman ilan silemez", Firlatir<UnauthorizedAccessException>(() => servis.Sil(danisman, fotolu.Id)));
var silinenFotolar = servis.Sil(new Yonetici(9, "Y", "y"), fotolu.Id);
Kontrol("Yönetici ilanı siler", servis.Bul(fotolu.Id) is null && silinenFotolar.Count == 2);
var iptalRandevu = randevular.Tumu[0];
randevular.Iptal(danisman, iptalRandevu);
Kontrol("Randevu iptal edilir", randevular.Tumu.Count == 0);
Kontrol("Müşteri randevu iptal edemez", Firlatir<UnauthorizedAccessException>(() => randevular.Iptal(musteri, iptalRandevu)));
Kontrol("Yönetici kendini silemez", Firlatir<ArgumentException>(() => kullanicilar.Sil(ilk, ilk.Id)));
kullanicilar.Sil(ilk, 2);
Kontrol("Yönetici hesabı siler", kullanicilar.Bul(2) is null);
var malatya = Emlak.Core.Harita.TurkiyeSekli.Merkez("Malatya");
Kontrol("İl merkezi bulunur", malatya is { Enlem: > 37.5 and < 39.5, Boylam: > 37 and < 39 });
var aciklamali = servis.Ekle(danisman, new IlanFormu { Kategori = "Konut", Baslik = "Açıklamalı", Fiyat = 1, MetreKare = 90, Sehir = "Van", Ilce = "Tuşba", Aciklama = "  Güney cephe.  " });
Kontrol("Açıklama ilana ve forma geçer", aciklamali.Aciklama == "Güney cephe." && IlanFabrikasi.FormaCevir(aciklamali).Aciklama == "Güney cephe.");
Kontrol("Çok uzun açıklama reddedilir", Firlatir<ArgumentException>(() => aciklamali.AciklamaDegistir(new string('a', Ilan.EnUzunAciklama + 1))));
var yzBilgi = IlanYazari.BilgiMetni(new IlanFormu { Kategori = "Konut", Sehir = "İstanbul", Ilce = "Kadıköy", MetreKare = 120, OdaSayisi = 3, Aciklama = "metroya 5 dk" });
Kontrol("Yapay zekâya ilan bilgileri gider", yzBilgi.Contains("Kadıköy / İstanbul") && yzBilgi.Contains("3+1") && yzBilgi.Contains("120 m²") && yzBilgi.Contains("metroya 5 dk"));
Kontrol("Yapay zekâ cevabı okunur", IlanYazari.Cevapla("""{"candidates":[{"content":{"parts":[{"text":"plan","thought":true},{"text":" Ferah bir daire. "}]}}]}""") == "Ferah bir daire.");
var anahtarsiz = new IlanYazari(new HttpClient(), null);
Kontrol("Anahtar yoksa yapay zekâ kapalıdır", !anahtarsiz.Hazir && Firlatir<InvalidOperationException>(() => anahtarsiz.AciklamaYazAsync(new IlanFormu()).GetAwaiter().GetResult()));

// ---------- Yapay zekâ: internete çıkmadan, modelin cevabını okuyan kodu sınar ----------
var yz = new EmlakAsistani(new GeminiIstemcisi(new HttpClient(), null));
var arama = yz.Arama.Cozumle("```json\n" + """{"kategori":"Konut","tur":"satılık","sehir":"istanbul","enAzFiyat":5000000,"enCokFiyat":2000000,"enAzOda":3,"arama":"Kadıköy"}""" + "\n```", "");
Kontrol("Akıllı arama: cevap filtreye çevrilir", arama.Filtre is { Kategori: "Konut", Tur: IlanTuru.Satilik, Sehir: "İstanbul", EnAzOda: 3, Arama: "Kadıköy" });
Kontrol("Akıllı arama: ters fiyat aralığı düzeltilir", arama.Filtre.EnAzFiyat == 2_000_000 && arama.Filtre.EnCokFiyat == 5_000_000);
var uydurma = yz.Arama.Cozumle("""{"kategori":"Villa","sehir":"Atlantis","tur":"Takas","enCokFiyat":-5}""", "");
Kontrol("Akıllı arama: bilinmeyen şehir ve kategori atılır", uydurma.Filtre is { Kategori: null, Sehir: null, Tur: null, EnCokFiyat: null });
Kontrol("Akıllı arama: 'İşyeri' İş Yeri olur", yz.Arama.Cozumle("""{"kategori":"İşyeri"}""", "").Filtre.Kategori == "İş Yeri");
Kontrol("Akıllı arama: bozuk cevap anlaşılır hata verir", Firlatir<InvalidOperationException>(() => yz.Arama.Cozumle("bu json değil", "")));
Kontrol("Akıllı arama: özet okunur", AkilliArama.Ozetle(arama.Filtre).StartsWith("İstanbul · Konut · Satılık"));
Kontrol("Akıllı arama: filtre aramada çalışır", servis.Ara(new IlanFiltresi { Sehir = "Malatya", Kategori = "Konut" }).All(i => i.Sehir == "Malatya" && i is Konut));

Konut Ev(int id, string sehir, decimal fiyat) => new(id, $"Ev {id}", IlanTuru.Satilik, fiyat, 100, sehir, "Merkez", 38, 38, 3, 5, false);
var evler = new List<Ilan> { Ev(101, "Van", 1_000_000), Ev(102, "Van", 1_200_000), Ev(103, "Van", 1_400_000), Ev(104, "Muş", 9_000_000) };
var pahali = PiyasaKarsilastirmasi.Hesapla(Ev(105, "Van", 2_000_000), evler);
Kontrol("Fiyat analizi: aynı şehrin benzerleriyle karşılaştırır", pahali is { Kapsam: "Van", BenzerSayisi: 3, OrtalamaMetreKareFiyati: 12_000, Seviye: FiyatSeviyesi.Yuksek });
Kontrol("Fiyat analizi: benzer azsa Türkiye geneline bakar", PiyasaKarsilastirmasi.Hesapla(Ev(106, "Muş", 1_000_000), evler) is { Kapsam: "Türkiye geneli", BenzerSayisi: 4 });
Kontrol("Fiyat analizi: ucuz ilan uygun çıkar", PiyasaKarsilastirmasi.Hesapla(Ev(107, "Van", 900_000), evler).Seviye == FiyatSeviyesi.Uygun);
Kontrol("Fiyat yorumuna hesaplanan sayılar gider", yz.FiyatYorumcusu.MesajOlustur(new(evler[0], pahali)).Contains("12.000"));

var randevu = Randevu.Yukle(evler[0], "Zeynep Kaya", "05551112233", new DateTime(2027, 1, 5, 14, 0, 0));
Kontrol("Müşteri mesajı: ad modele gitmez", !yz.MesajYazari.MesajOlustur(randevu).Contains("Zeynep"));
Kontrol("Müşteri mesajı: ad bizim tarafta yerine konur", yz.MesajYazari.Cozumle("Merhaba [AD], yarın görüşmek üzere. Anahtar Emlak", randevu).StartsWith("Merhaba Zeynep,"));
var portfoy = yz.Portfoy.MesajOlustur(new("Özetle", servis.Tumu, [randevu]));
Kontrol("Portföy asistanına ilanlar gider, kişisel bilgi gitmez", portfoy.Contains(servis.Tumu[0].Baslik) && !portfoy.Contains("Zeynep") && !portfoy.Contains("0555"));
Kontrol("Anahtar yoksa asistan istek göndermez", Firlatir<InvalidOperationException>(() => yz.Portfoy.CalistirAsync(new("Özetle", servis.Tumu, [])).GetAwaiter().GetResult()));
Kontrol("Sunucu yoğunluğu (503) tekrar denenir", GeminiIstemcisi.TekrarDenenebilir(503) && GeminiIstemcisi.TekrarDenenebilir(500));
Kontrol("Kota (429) ve anahtar (401) hatası tekrar denenmez", !GeminiIstemcisi.TekrarDenenebilir(429) && !GeminiIstemcisi.TekrarDenenebilir(401));

Console.WriteLine(hata == 0 ? "\nHepsi geçti." : $"\n{hata} hata var.");
return hata;
