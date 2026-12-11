namespace Emlak.Core.Servisler;

public record KrediSonucu(decimal AylikTaksit, decimal ToplamOdeme, decimal ToplamFaiz);

public static class KrediHesaplayici
{
    /// <param name="aylikFaizYuzde">Aylık faiz, yüzde olarak (2,5 için 2.5).</param>
    public static KrediSonucu Hesapla(decimal tutar, decimal aylikFaizYuzde, int vadeAy)
    {
        if (tutar <= 0) throw new ArgumentOutOfRangeException(nameof(tutar));
        if (aylikFaizYuzde < 0) throw new ArgumentOutOfRangeException(nameof(aylikFaizYuzde));
        if (vadeAy <= 0) throw new ArgumentOutOfRangeException(nameof(vadeAy));

        double r = (double)aylikFaizYuzde / 100;
        double taksit = r == 0
            ? (double)tutar / vadeAy
            : (double)tutar * r / (1 - Math.Pow(1 + r, -vadeAy));

        decimal aylik = Math.Round((decimal)taksit, 2);
        decimal toplam = aylik * vadeAy;
        return new KrediSonucu(aylik, toplam, toplam - tutar);
    }
}
