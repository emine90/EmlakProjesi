using Emlak.Core.Modeller;

namespace Emlak.Core.Servisler;

public class RandevuServisi(IVeriDeposu depo, IlanServisi ilanlar)
{
    private readonly List<Randevu> _randevular = depo.RandevulariOku(ilanlar.Tumu);
    private readonly Lock _kilit = new();   // aynı anda gelen iki istek çakışmasın

    public List<Randevu> Tumu
    {
        get { lock (_kilit) return _randevular.OrderBy(r => r.Zaman).ToList(); }
    }

    /// <summary>Bir ilan için o gün boş olan saatler (09:00 - 17:00).</summary>
    public List<DateTime> BosSaatler(Ilan ilan, DateTime gun)
    {
        lock (_kilit)
            return Enumerable.Range(9, 9)
                .Select(saat => gun.Date.AddHours(saat))
                .Where(z => z > DateTime.Now && !_randevular.Any(r => r.Ilan.Id == ilan.Id && r.Zaman == z))
                .ToList();
    }

    public void Al(Randevu randevu)
    {
        lock (_kilit)
        {
            if (randevu.Ilan.Durum != IlanDurumu.Yayinda)
                throw new InvalidOperationException("Bu ilan yayından kalkmış.");
            if (!BosSaatler(randevu.Ilan, randevu.Zaman).Contains(randevu.Zaman))
                throw new InvalidOperationException("Bu saat dolu, başka bir saat seç.");
            depo.RandevuYaz(randevu);
            _randevular.Add(randevu);
        }
    }
}
