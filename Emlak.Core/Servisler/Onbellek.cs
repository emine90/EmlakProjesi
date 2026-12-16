namespace Emlak.Core.Servisler;

// GENERİK SINIF: her türden listeyi (ilan, randevu, kullanıcı) bellekte tutar.
// Veritabanı başka bir uygulama tarafından değiştirildiyse (sürüm farklıysa) listeyi yeniden okur.
// Böylece masaüstünde eklenen ilan web sitesinde, web'de alınan randevu masaüstünde görünür.
public sealed class Onbellek<T>(Func<long> surumAl, Func<List<T>> yukle)
{
    private List<T>? _liste;
    private long _surum;

    /// <summary>Güncel liste. Çağıran taraf kilitlemeden sorumludur.</summary>
    public List<T> Liste
    {
        get
        {
            long surum = surumAl();
            if (_liste is null || surum != _surum)
            {
                _liste = yukle();
                _surum = surum;
            }
            return _liste;
        }
    }
}
