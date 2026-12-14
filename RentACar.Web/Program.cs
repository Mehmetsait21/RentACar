using RentACar.Web;
using System.Globalization;
using RentACar.Business;
using RentACar.Business.Oneri;
using RentACar.DataAccess;

var builder = WebApplication.CreateBuilder(args);

// Türkçe tarih/para biçimi: 1.234,50 ₺ ve gg.aa.yyyy
var tr = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = tr;
CultureInfo.DefaultThreadCurrentUICulture = tr;

// Veritabanı dosyası appsettings.json'dan okunur (masaüstü uygulamayla AYNI rentacar.db).
// Göreli yol, projenin klasörüne göre çözülür.
string yol = builder.Configuration["Veritabani:Yol"]
    ?? throw new InvalidOperationException("appsettings.json içinde Veritabani:Yol tanımlı değil.");
RentACarDbContext.VeritabaniYolu = Path.GetFullPath(yol, builder.Environment.ContentRootPath);

// Dosya yoksa (ör. masaüstü uygulama hiç çalıştırılmadıysa) örnek verilerle oluşturulur
Directory.CreateDirectory(Path.GetDirectoryName(RentACarDbContext.VeritabaniYolu)!);
VeritabaniBaslatici.Baslat();

builder.Services.AddRazorPages();

// Şube, kampanya, yorum gibi vitrin verileri Data klasöründeki JSON dosyalarından okunur
builder.Services.AddSingleton<RentACar.Web.Veri.VeriDeposu>();

// Web'de her istek kendi DbContext'ini kullanır (masaüstündeki gibi ortak bağlam paylaşılmaz)
builder.Services.AddDbContext<RentACarDbContext>();
builder.Services.AddScoped<AracServisi>();
builder.Services.AddScoped<KiralamaServisi>();

// Yapay zekâ önerisi: GEMINI_API_KEY varsa Gemini, yoksa kural tabanlı motor
builder.Services.AddSingleton(OneriServisiFabrikasi.Olustur());

var app = builder.Build();
Bicim.WebRoot = app.Environment.WebRootPath ?? string.Empty;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
