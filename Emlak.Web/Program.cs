using System.Globalization;
using Emlak.Core.Servisler;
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

// Bütün veriler Emlak.Web klasöründeki emlak.db dosyasında durur.
builder.Services.AddSingleton<IVeriDeposu>(new SqliteDepo(Path.Combine(builder.Environment.ContentRootPath, "emlak.db")));
builder.Services.AddSingleton(s => OrnekVeri.Olustur(s.GetRequiredService<IVeriDeposu>()));
builder.Services.AddSingleton<RandevuServisi>();
builder.Services.AddSingleton<KullaniciServisi>();

var fotografKlasoru = Path.Combine(builder.Environment.ContentRootPath, "fotograflar");
Directory.CreateDirectory(fotografKlasoru);
builder.Services.AddSingleton(new FotografDeposu(fotografKlasoru));
builder.Services.AddScoped<Oturum>();   // her ziyaretçiye ayrı oturum

var app = builder.Build();

// Yüklenen fotoğraflar /fotograflar adresinden sunulur.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(fotografKlasoru),
    RequestPath = FotografDeposu.Adres
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
