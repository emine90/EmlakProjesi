using System.Globalization;
using Emlak.Core.Modeller;
using Emlak.Core.Servisler;
using Microsoft.Data.Sqlite;

namespace Emlak.Veri;

public class SqliteDepo : IVeriDeposu
{
    private readonly string _baglanti;
    private readonly string _dosya;

    public SqliteDepo(string dosya)
    {
        _dosya = dosya;
        _baglanti = $"Data Source={dosya}";
        Calistir("""
            CREATE TABLE IF NOT EXISTS Ilanlar (
                Id INTEGER PRIMARY KEY, Kategori TEXT NOT NULL, Tur INTEGER NOT NULL, Baslik TEXT NOT NULL,
                Fiyat TEXT NOT NULL, MetreKare REAL NOT NULL, Sehir TEXT NOT NULL, Ilce TEXT NOT NULL,
                Enlem REAL NOT NULL, Boylam REAL NOT NULL, Durum INTEGER NOT NULL,
                OdaSayisi INTEGER NOT NULL, BinaYasi INTEGER NOT NULL, Esyali INTEGER NOT NULL,
                Imarli INTEGER NOT NULL, KullanimAmaci TEXT NOT NULL, Aciklama TEXT NOT NULL DEFAULT '')
            """);
        // Açıklama sütunu sonradan eklendi; eski veritabanlarına bir kez eklenir.
        if (!Oku("SELECT name FROM pragma_table_info('Ilanlar')", r => r.GetString(0)).Contains("Aciklama"))
            Calistir("ALTER TABLE Ilanlar ADD COLUMN Aciklama TEXT NOT NULL DEFAULT ''");
        Calistir("""
            CREATE TABLE IF NOT EXISTS Randevular (
                IlanId INTEGER NOT NULL REFERENCES Ilanlar(Id), Zaman TEXT NOT NULL,
                AdSoyad TEXT NOT NULL, Telefon TEXT NOT NULL, PRIMARY KEY (IlanId, Zaman))
            """);
        Calistir("""
            CREATE TABLE IF NOT EXISTS Fotograflar (
                IlanId INTEGER NOT NULL REFERENCES Ilanlar(Id), Sira INTEGER NOT NULL,
                Dosya TEXT NOT NULL, PRIMARY KEY (IlanId, Sira))
            """);
        Calistir("""
            CREATE TABLE IF NOT EXISTS Kullanicilar (
                Id INTEGER PRIMARY KEY, AdSoyad TEXT NOT NULL, Eposta TEXT NOT NULL UNIQUE,
                Rol TEXT NOT NULL, SifreOzeti TEXT NOT NULL)
            """);
        Calistir("""
            CREATE TABLE IF NOT EXISTS Favoriler (
                KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(Id),
                IlanId INTEGER NOT NULL REFERENCES Ilanlar(Id), PRIMARY KEY (KullaniciId, IlanId))
            """);
    }

    // Her kayıtta veritabanı dosyasının değişme zamanı değişir; diğer uygulama bunu görüp yeniden okur.
    public long Surum
    {
        get
        {
            var bilgi = new FileInfo(_dosya);
            return bilgi.Exists ? bilgi.LastWriteTimeUtc.Ticks ^ bilgi.Length : 0;
        }
    }

    public List<Ilan> IlanlariOku() => Oku("""
        SELECT Id, Kategori, Tur, Baslik, Fiyat, MetreKare, Sehir, Ilce, Enlem, Boylam,
               OdaSayisi, BinaYasi, Esyali, Imarli, KullanimAmaci, Durum, Aciklama FROM Ilanlar ORDER BY Id
        """, r =>
    {
        var ilan = IlanFabrikasi.Olustur(r.GetInt32(0), new IlanFormu
        {
            Kategori = r.GetString(1),
            Tur = (IlanTuru)r.GetInt32(2),
            Baslik = r.GetString(3),
            Fiyat = decimal.Parse(r.GetString(4), CultureInfo.InvariantCulture),
            MetreKare = r.GetDouble(5),
            Sehir = r.GetString(6),
            Ilce = r.GetString(7),
            Enlem = r.GetDouble(8),
            Boylam = r.GetDouble(9),
            OdaSayisi = r.GetInt32(10),
            BinaYasi = r.GetInt32(11),
            Esyali = r.GetInt32(12) == 1,
            Imarli = r.GetInt32(13) == 1,
            KullanimAmaci = r.GetString(14),
            Aciklama = r.GetString(16)
        });
        if (r.GetInt32(15) == (int)IlanDurumu.Kapandi) ilan.Kapat();
        return ilan;
    });

    public void IlanYaz(Ilan ilan)
    {
        var f = IlanFabrikasi.FormaCevir(ilan);
        Calistir("""
            INSERT INTO Ilanlar (Id, Kategori, Tur, Baslik, Fiyat, MetreKare, Sehir, Ilce, Enlem, Boylam, Durum, OdaSayisi, BinaYasi, Esyali, Imarli, KullanimAmaci, Aciklama)
            VALUES ($id, $kategori, $tur, $baslik, $fiyat, $m2, $sehir, $ilce, $enlem, $boylam, $durum, $oda, $yas, $esyali, $imarli, $kullanim, $aciklama)
            ON CONFLICT (Id) DO UPDATE SET Kategori = excluded.Kategori, Tur = excluded.Tur, Baslik = excluded.Baslik,
                Fiyat = excluded.Fiyat, MetreKare = excluded.MetreKare, Sehir = excluded.Sehir, Ilce = excluded.Ilce,
                Enlem = excluded.Enlem, Boylam = excluded.Boylam, Durum = excluded.Durum, OdaSayisi = excluded.OdaSayisi,
                BinaYasi = excluded.BinaYasi, Esyali = excluded.Esyali, Imarli = excluded.Imarli, KullanimAmaci = excluded.KullanimAmaci,
                Aciklama = excluded.Aciklama
            """,
            ("$id", ilan.Id), ("$kategori", f.Kategori), ("$tur", (int)f.Tur), ("$baslik", f.Baslik),
            ("$fiyat", f.Fiyat.ToString(CultureInfo.InvariantCulture)), ("$m2", f.MetreKare), ("$sehir", f.Sehir ?? ""), ("$ilce", f.Ilce),
            ("$enlem", f.Enlem), ("$boylam", f.Boylam), ("$durum", (int)ilan.Durum), ("$oda", f.OdaSayisi), ("$yas", f.BinaYasi),
            ("$esyali", f.Esyali ? 1 : 0), ("$imarli", f.Imarli ? 1 : 0), ("$kullanim", f.KullanimAmaci ?? ""), ("$aciklama", f.Aciklama ?? ""));
    }

    public void IlanSil(int ilanId) => Toplu(
        ("DELETE FROM Favoriler WHERE IlanId = $id", [("$id", ilanId)]),
        ("DELETE FROM Randevular WHERE IlanId = $id", [("$id", ilanId)]),
        ("DELETE FROM Fotograflar WHERE IlanId = $id", [("$id", ilanId)]),
        ("DELETE FROM Ilanlar WHERE Id = $id", [("$id", ilanId)]));

    public List<(int IlanId, string Dosya)> FotograflariOku() =>
        Oku("SELECT IlanId, Dosya FROM Fotograflar ORDER BY IlanId, Sira", r => (r.GetInt32(0), r.GetString(1)));

    public void FotograflariYaz(int ilanId, IReadOnlyList<string> dosyalar) => Toplu(
        [("DELETE FROM Fotograflar WHERE IlanId = $ilan", [("$ilan", ilanId)]),
         .. dosyalar.Select((dosya, sira) => ("INSERT INTO Fotograflar (IlanId, Sira, Dosya) VALUES ($ilan, $sira, $dosya)",
             new (string, object)[] { ("$ilan", ilanId), ("$sira", sira), ("$dosya", dosya) }))]);

    public List<Randevu> RandevulariOku(IReadOnlyList<Ilan> ilanlar)
    {
        var numarayla = ilanlar.ToDictionary(i => i.Id);
        return Oku("SELECT IlanId, AdSoyad, Telefon, Zaman FROM Randevular", r =>
            Randevu.Yukle(numarayla[r.GetInt32(0)], r.GetString(1), r.GetString(2),
                DateTime.ParseExact(r.GetString(3), "s", CultureInfo.InvariantCulture)));
    }

    public void RandevuYaz(Randevu v) => Calistir(
        "INSERT INTO Randevular (IlanId, Zaman, AdSoyad, Telefon) VALUES ($ilan, $zaman, $ad, $tel)",
        ("$ilan", v.Ilan.Id), ("$zaman", v.Zaman.ToString("s", CultureInfo.InvariantCulture)), ("$ad", v.AdSoyad), ("$tel", v.Telefon));

    public void RandevuSil(int ilanId, DateTime zaman) => Calistir(
        "DELETE FROM Randevular WHERE IlanId = $ilan AND Zaman = $zaman",
        ("$ilan", ilanId), ("$zaman", zaman.ToString("s", CultureInfo.InvariantCulture)));

    public List<KullaniciKaydi> KullanicilariOku() => Oku(
        "SELECT Id, AdSoyad, Eposta, Rol, SifreOzeti FROM Kullanicilar ORDER BY Id",
        r => new KullaniciKaydi(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4)));

    public void KullaniciYaz(KullaniciKaydi k) => Calistir("""
        INSERT INTO Kullanicilar (Id, AdSoyad, Eposta, Rol, SifreOzeti) VALUES ($id, $ad, $eposta, $rol, $ozet)
        ON CONFLICT (Id) DO UPDATE SET Rol = excluded.Rol
        """, ("$id", k.Id), ("$ad", k.AdSoyad), ("$eposta", k.Eposta), ("$rol", k.Rol), ("$ozet", k.SifreOzeti));

    public void KullaniciSil(int kullaniciId) => Toplu(
        ("DELETE FROM Favoriler WHERE KullaniciId = $id", [("$id", kullaniciId)]),
        ("DELETE FROM Kullanicilar WHERE Id = $id", [("$id", kullaniciId)]));

    public List<int> FavorileriOku(int kullaniciId) =>
        Oku("SELECT IlanId FROM Favoriler WHERE KullaniciId = $k", r => r.GetInt32(0), ("$k", kullaniciId));

    public void FavoriYaz(int kullaniciId, int ilanId, bool ekle) => Calistir(
        ekle ? "INSERT OR IGNORE INTO Favoriler (KullaniciId, IlanId) VALUES ($k, $i)"
             : "DELETE FROM Favoriler WHERE KullaniciId = $k AND IlanId = $i",
        ("$k", kullaniciId), ("$i", ilanId));

    // Değerler SQL metnine eklenmez, parametre olarak gider; böylece SQL enjeksiyonu yapılamaz.
    private void Calistir(string sql, params (string Ad, object Deger)[] degerler)
    {
        using var baglanti = new SqliteConnection(_baglanti);
        baglanti.Open();
        using var komut = Hazirla(baglanti, sql, degerler);
        komut.ExecuteNonQuery();
    }

    // Birden çok komut tek işlem (transaction) olarak çalışır: ya hepsi olur ya hiçbiri.
    private void Toplu(params (string Sql, (string Ad, object Deger)[] Degerler)[] komutlar)
    {
        using var baglanti = new SqliteConnection(_baglanti);
        baglanti.Open();
        using var islem = baglanti.BeginTransaction();
        foreach (var (sql, degerler) in komutlar)
        {
            using var komut = Hazirla(baglanti, sql, degerler);
            komut.Transaction = islem;
            komut.ExecuteNonQuery();
        }
        islem.Commit();
    }

    private List<T> Oku<T>(string sql, Func<SqliteDataReader, T> cevir, params (string Ad, object Deger)[] degerler)
    {
        using var baglanti = new SqliteConnection(_baglanti);
        baglanti.Open();
        using var komut = Hazirla(baglanti, sql, degerler);
        using var okuyucu = komut.ExecuteReader();
        var sonuc = new List<T>();
        while (okuyucu.Read()) sonuc.Add(cevir(okuyucu));
        return sonuc;
    }

    private static SqliteCommand Hazirla(SqliteConnection baglanti, string sql, (string Ad, object Deger)[] degerler)
    {
        var komut = baglanti.CreateCommand();
        komut.CommandText = sql;
        foreach (var (ad, deger) in degerler) komut.Parameters.AddWithValue(ad, deger);
        return komut;
    }
}
