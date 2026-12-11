using System.Globalization;
using System.Text;

namespace Emlak.Web.Harita;

// Ana sayfanın arka planı: alacakaranlıkta bir şehir. Bir kez üretilir, her ziyaretçiye aynısı gösterilir.
public static class Manzara
{
    public static readonly string Svg = Uret();

    private static string Uret()
    {
        var r = new Random(26);
        var sb = new StringBuilder();
        string S(double d) => d.ToString("0.#", CultureInfo.InvariantCulture);
        const int W = 1440, H = 520;

        sb.Append($"""<svg class="manzara" viewBox="0 0 {W} {H}" preserveAspectRatio="xMidYMax slice" aria-hidden="true">""");
        sb.Append("""
            <defs>
              <linearGradient id="gok" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0" stop-color="#15123A"/><stop offset=".45" stop-color="#3A2B86"/>
                <stop offset=".75" stop-color="#9B4A9C"/><stop offset="1" stop-color="#FF8A5B"/>
              </linearGradient>
              <radialGradient id="gunes" cx=".5" cy=".5" r=".5">
                <stop offset="0" stop-color="#FFE3A3"/><stop offset=".55" stop-color="#FFB35C"/><stop offset="1" stop-color="#FF8A5B" stop-opacity="0"/>
              </radialGradient>
            </defs>
            <rect width="1440" height="520" fill="url(#gok)"/>
            <circle cx="1030" cy="372" r="170" fill="url(#gunes)" opacity=".55"/>
            <circle cx="1030" cy="372" r="74" fill="#FFC978"/>
            """);

        // Yıldızlar
        for (int i = 0; i < 70; i++)
            sb.Append($"""<circle class="yildiz" cx="{S(r.NextDouble() * W)}" cy="{S(r.NextDouble() * 230)}" r="{S(0.6 + r.NextDouble() * 1.3)}" style="animation-delay:{S(r.NextDouble() * 5)}s"/>""");

        // Bulutlar
        foreach (var (x, y, o) in new[] { (180.0, 120.0, .16), (760.0, 80.0, .12), (1180.0, 170.0, .14) })
            sb.Append($"""<g class="bulut" opacity="{S(o)}"><ellipse cx="{S(x)}" cy="{S(y)}" rx="120" ry="20" fill="#fff"/><ellipse cx="{S(x + 40)}" cy="{S(y - 14)}" rx="60" ry="22" fill="#fff"/></g>""");

        // Uzak dağlar
        Dag(sb, r, 360, 90, "#5B3C9E", .8);
        Dag(sb, r, 395, 70, "#432F86", 1);

        // Şehir silueti: binalar ve yanan pencereler
        for (double x = -20; x < W; )
        {
            double en = 38 + r.Next(0, 50), boy = 60 + r.Next(0, 150), ust = 470 - boy;
            sb.Append($"""<rect x="{S(x)}" y="{S(ust)}" width="{S(en)}" height="{S(boy + 60)}" fill="#2A1F66"/>""");
            for (double py = ust + 12; py < 455; py += 18)
                for (double px = x + 8; px < x + en - 10; px += 14)
                    if (r.NextDouble() < 0.33)
                        sb.Append($"""<rect class="pencere" x="{S(px)}" y="{S(py)}" width="6" height="8" style="animation-delay:{S(r.NextDouble() * 9)}s"/>""");
            x += en + r.Next(2, 10);
        }

        // Ön sıradaki evler ve kayısı ağaçları
        sb.Append("""<rect x="0" y="470" width="1440" height="60" fill="#17123F"/>""");
        for (double x = 10; x < W; x += 120 + r.Next(0, 70))
        {
            if (r.NextDouble() < 0.45)
            {
                sb.Append($"""<rect x="{S(x + 30)}" y="458" width="6" height="16" fill="#120E33"/><circle cx="{S(x + 33)}" cy="446" r="20" fill="#1E1650"/>""");
                for (int k = 0; k < 5; k++)
                    sb.Append($"""<circle cx="{S(x + 21 + r.Next(0, 24))}" cy="{S(436 + r.Next(0, 20))}" r="2.6" fill="#FF9A4D"/>""");
            }
            else
            {
                sb.Append($"""<path d="M{S(x)} 474 V438 L{S(x + 32)} 414 L{S(x + 64)} 438 V474Z" fill="#1E1650"/><rect x="{S(x + 22)}" y="444" width="10" height="12" fill="#FFD27A"/>""");
            }
        }
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static void Dag(StringBuilder sb, Random r, double taban, double yukseklik, string renk, double opaklik)
    {
        var d = new StringBuilder($"M0 520 L0 {taban}");
        for (int x = 0; x <= 1440; x += 80)
            d.Append($" L{x} {(taban - r.NextDouble() * yukseklik).ToString("0", CultureInfo.InvariantCulture)}");
        d.Append(" L1440 520Z");
        sb.Append($"""<path d="{d}" fill="{renk}" opacity="{opaklik.ToString(CultureInfo.InvariantCulture)}"/>""");
    }
}
