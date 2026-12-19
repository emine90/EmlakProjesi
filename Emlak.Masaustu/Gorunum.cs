using System.IO;
using System.Reflection;

namespace Emlak.Masaustu;

// Web sitesiyle aynı renkler ve logo.
internal static class Gorunum
{
    public static readonly Color Lacivert = ColorTranslator.FromHtml("#17133F");
    public static readonly Color Mor = ColorTranslator.FromHtml("#5B4CF5");
    public static readonly Color Mercan = ColorTranslator.FromHtml("#FF6B4A");
    public static readonly Color Amber = ColorTranslator.FromHtml("#FFC978");
    public static readonly Color Soluk = ColorTranslator.FromHtml("#66628A");

    public static Image Logo() => Image.FromStream(Kaynak("logo.png"));

    public static Icon Ikon() => new(Kaynak("ikon.ico"));

    private static Stream Kaynak(string ad) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream($"Emlak.Masaustu.{ad}")
        ?? throw new InvalidOperationException($"{ad} bulunamadı.");
}
