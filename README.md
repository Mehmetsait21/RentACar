# TAYŞİ Rent a Car

Nesne Tabanlı Programlama dersi dönem projesi: araç kiralama masaüstü uygulaması ve web sitesi.

| Proje | İçerik |
|---|---|
| `RentACar.Core` | Entity'ler, veri erişimi (SQLite + EF Core), iş kuralları, araç öneri servisi |
| `RentACar` | DevExpress WinForms masaüstü uygulaması |
| `RentACar.Web` | ASP.NET Core Razor Pages web sitesi |

## Çalıştırma

`RentACar.sln` dosyasını Visual Studio ile açıp `RentACar` (masaüstü) veya `RentACar.Web` (web) projesini başlatın.
Komut satırından:

```powershell
dotnet run --project RentACar
dotnet run --project RentACar.Web
```

## Yapay zekâ özelliği: Araç Asistanı

- **Masaüstü:** Ribbon'da **Yapay Zekâ → Araç Asistanı**.
- **Web:** menüde **Akıllı Asistan**.

İhtiyacınızı yazıp tarih aralığını seçtiğinizde en uygun en fazla 3 araç, gerekçesi ve tahmini toplam fiyatıyla listelenir.

### API anahtarını ayarlama

Anahtarı [Google AI Studio](https://aistudio.google.com/apikey) üzerinden ücretsiz alabilirsiniz.
Uygulama anahtarı **yalnızca** `GEMINI_API_KEY` ortam değişkeninden okur.

Windows'ta kalıcı olarak (PowerShell):

```powershell
setx GEMINI_API_KEY "buraya-kendi-anahtariniz"
```

`setx` sadece **sonradan açılan** programlarda geçerli olur: Visual Studio'yu ve terminali kapatıp yeniden açın.

Sadece açık olan terminal için:

```powershell
$env:GEMINI_API_KEY = "buraya-kendi-anahtariniz"
dotnet run --project RentACar
```

> Anahtarı koda, `appsettings.json` dosyasına veya repoya **asla** yazmayın.

Varsayılan model `gemini-3.8-flash`'tır. Başka bir model denemek için `GEMINI_MODEL` ortam değişkenini ayarlayabilirsiniz.

### Anahtar yoksa ne olur?

Uygulama yine çalışır. Anahtar tanımlı değilse ya da Gemini hata verirse (geçersiz anahtar, kota, internet yok,
zaman aşımı) **kural tabanlı yedek motor** otomatik olarak devreye girer. Bu motor isteğinizdeki kişi sayısı,
bagaj, bütçe, vites ve yakıt tercihine göre araçları puanlar. Hangi motorun kullanıldığı ekranın altında
yazar (**Gemini** / **Kural tabanlı**).

### Gemini'ye hangi bilgiler gider?

Yalnızca müsait araçların bilgileri (plaka, marka, model, kategori, yakıt, vites, koltuk, bagaj, günlük ücret),
yazdığınız istek ve kiralama gün sayısı. Müşteri kayıtlarından hiçbir bilgi gönderilmez. İstek kutusuna kişisel
bilgi yazmayın: ücretsiz katmanda gönderilen içerik Google tarafından ürünlerini geliştirmek için kullanılabilir.

Toplam fiyatı yapay zekâ değil, uygulamanın kendi fiyat hesaplayıcısı (`IFiyatHesaplayici`) hesaplar.
