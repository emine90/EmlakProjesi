using System.Globalization;
using Emlak.Core.Servisler;
using Emlak.Veri;
using Emlak.Web;
using Emlak.Web.Components;
using Microsoft.Extensions.FileProviders;

// Fiyat ve tarihler Türkçe biçimde gösterilsin (9.500.000).
var tr = CultureInfo.GetCultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = tr;
CultureInfo.DefaultThreadCurrentUICulture = tr;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddDevExpressBlazor(_ => { });

// Veritabanı ve fotoğraflar masaüstü uygulamasıyla ortak klasörde durur (bkz. VeriYolu).
VeriYolu.Hazirla(eskiKlasor: builder.Environment.ContentRootPath);
builder.Services.AddSingleton<IVeriDeposu>(new SqliteDepo(VeriYolu.Veritabani));
builder.Services.AddSingleton(s => OrnekVeri.Olustur(s.GetRequiredService<IVeriDeposu>()));
builder.Services.AddSingleton<RandevuServisi>();
builder.Services.AddSingleton<KullaniciServisi>();

// Yapay zekâ ile ilan açıklaması (Google Gemini, ücretsiz anahtar: aistudio.google.com/apikey).
// Anahtar: GEMINI_API_KEY ortam değişkeni ya da appsettings.Development.json içinde
// "Gemini": { "ApiKey": "..." } (bu dosya git'e gitmez).
builder.Services.AddSingleton(_ => IlanYazari.Olustur(
    builder.Configuration["Gemini:ApiKey"], builder.Configuration["Gemini:Model"]));

builder.Services.AddSingleton<FotografDeposu>();
builder.Services.AddScoped<Oturum>();   // her ziyaretçiye ayrı oturum

var app = builder.Build();

// Yüklenen fotoğraflar /fotograflar adresinden sunulur.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(VeriYolu.Fotograflar),
    RequestPath = FotografDeposu.Adres
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
