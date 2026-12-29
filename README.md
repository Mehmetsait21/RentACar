# TAYŞİ Rent a Car

Nesne Tabanlı Programlama dersi dönem projesi: **araç kiralama masaüstü uygulaması** (DevExpress WinForms) ve aynı iş katmanını kullanan **web sitesi** (ASP.NET Core Razor Pages).
Araç, kategori, müşteri, kiralama ve ödeme yönetimi yapılır; ayrıca yapay zekâ destekli bir **Araç Asistanı** ihtiyaca uygun araçları önerir.

## Proje Raporu

Projenin raporu (UML, GANT ve ER diyagramları, form açıklamaları, kurulum adımları): **[docs/Proje-Raporu.pdf](docs/Proje-Raporu.pdf)**

## Özellikler

**Masaüstü uygulaması**
- Ana Sayfa: araç sayıları, aktif kiralama, bugün teslim edilecekler ve toplam tahsilat özeti
- Araç, Kategori ve Müşteri yönetimi (ekle, düzenle, sil, ara, filtrele)
- Kiralama: müsaitlik kontrolü, kategoriye göre fiyat özeti, kiralamayı başlatma, iptal
- Ödeme alma (nakit/kart…), kalan borç takibi ve araç teslim alma
- Araç Asistanı: ihtiyacı yazıp tarih seçince en uygun 3 araç + gerekçe + tahmini toplam
- Görünüm sayfası: DevExpress tema ve renk paleti seçici; seçim sonraki açılışta hatırlanır (varsayılan: WXI koyu)
- Tüm arayüz ve mesajlar Türkçe

**Web sitesi**
- Araç listesi (kategori, vites, tarih filtreleri), araç detayı, fiyat hesaplama
- Akıllı Asistan (masaüstüyle aynı öneri servisi), kampanyalar, şubeler, kurumsal, SSS, iletişim

## Ekran görüntüleri

### Masaüstü uygulaması
| Yönetici ana sayfası | Araçlar |
|---|---|
| ![Yönetici ana sayfası](docs/ekran-goruntuleri/01-ana-sayfa.jpg) | ![Araçlar](docs/ekran-goruntuleri/02-araclar.jpg) |
| Araç durumu, gelir ve son 30 günün grafiği | Fotoğraflı kartlar, filtre ve sıralama |

| Kiralama: güvence ve ekstralar | Kiralama: özet ve onay |
|---|---|
| ![Kiralama: güvence ve ekstralar](docs/ekran-goruntuleri/03-sihirbaz-guvence.jpg) | ![Kiralama: özet ve onay](docs/ekran-goruntuleri/04-sihirbaz-onay.jpg) |
| Güvence paketi ve ek hizmet seçimi, canlı özet | Kampanya kodu, ödeme şekli ve şartların onayı |

| Kartla ödeme (demo) | Kiralamalar |
|---|---|
| ![Kartla ödeme (demo)](docs/ekran-goruntuleri/05-kart-odeme.jpg) | ![Kiralamalar](docs/ekran-goruntuleri/06-kiralamalar.jpg) |
| Gerçek ödeme alınmaz, kart bilgisi kaydedilmez | Durum sekmeleri, detay paneli, ödeme ve teslim alma |

| Müşteriler | Araç Asistanı |
|---|---|
| ![Müşteriler](docs/ekran-goruntuleri/07-musteriler.jpg) | ![Araç Asistanı](docs/ekran-goruntuleri/08-arac-asistani.jpg) |
| Kiralama geçmişi, harcama ve borç; TC maskeli | İhtiyaca göre en fazla üç araç önerisi (yedek motorla) |

### Web sitesi
![Web ana sayfa](docs/ekran-goruntuleri/06-web-ana-sayfa.png)
![Web araçlar](docs/ekran-goruntuleri/07-web-araclar.png)
![Web akıllı asistan](docs/ekran-goruntuleri/08-web-asistan.png)

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil / platform | C#, .NET 9 |
| Masaüstü arayüz | Windows Forms + **DevExpress WinForms** (Ribbon, GridControl, LayoutControl, XtraMessageBox) |
| Web | ASP.NET Core Razor Pages |
| Veritabanı | SQLite + Entity Framework Core 9 |
| Yapay zekâ | Google Gemini API (yedek: kural tabanlı motor) |

## Mimari (katmanlı yapı)

```
 UI (RentACar, WinForms)      Web (RentACar.Web, Razor Pages)
            \                        /
             v                      v
          Business  (RentACar.Core/Business: iş kuralları, fiyat, öneri)
                      |
                      v
          DataAccess (DbContext, IRepository<T>, Repository<T>)
                      |
                      v
                   SQLite (rentacar.db)
```

| Klasör | Görev |
|---|---|
| `RentACar.Core/Entities` | Veri sınıfları (`Arac`, `Musteri`, `Kategori`, `Kiralama`, `Odeme`), hepsi `BaseEntity`'den türer |
| `RentACar.Core/DataAccess` | `RentACarDbContext`, `IRepository<T>`, `Repository<T>`, `VeritabaniBaslatici` (veritabanı + örnek veri) |
| `RentACar.Core/Business` | Servisler, doğrulamalar, fiyat hesaplayıcılar, öneri servisleri |
| `RentACar/UI` | DevExpress formları; veritabanına doğrudan erişmez, Business katmanını kullanır |
| `RentACar.Web` | Razor Pages web sitesi |

## Kullanılan OOP kavramları

| Kavram | Nerede |
|---|---|
| **Kapsülleme** | `Entities/Arac.cs`, `Musteri.cs`: private alanlar, `set` içinde doğrulama (boş plaka, negatif ücret…) |
| **Kalıtım** | Tüm entity'ler `BaseEntity`'den türer; servisler `ServisBase`'den; fiyat hesaplayıcılar `FiyatHesaplayiciBase`'den |
| **Soyutlama / Polimorfizm** | `FiyatHesaplayiciBase` (abstract) → `Ekonomik/OrtaSinif/Suv/LuksFiyatHesaplayici`; kategoriye göre `FiyatHesaplayiciFabrikasi` seçer |
| **Interface** | `IRepository<T>`, `IFiyatHesaplayici`, `IAracOneriServisi` (Gemini ve kural tabanlı motor aynı arayüzü uygular) |
| **Generic** | `Repository<T> : IRepository<T> where T : BaseEntity` |
| **Koleksiyonlar / LINQ** | `List<T>`, `IEnumerable<T>` ve LINQ sorguları servislerde ve formlarda |
| **Hata yönetimi** | `try/catch` + `IsKuraliException`; hatalar Türkçe `XtraMessageBox` ile gösterilir |

## Kurulum ve çalıştırma

### Gereksinimler
- Windows 10/11, [.NET 9 SDK](https://dotnet.microsoft.com/download), Visual Studio 2022/2026 (isteğe bağlı)
- **DevExpress WinForms**: paketler NuGet'ten gelir (`DevExpress.Win.Design`). DevExpress NuGet beslemesi için geçerli bir DevExpress lisansı/deneme sürümü ve NuGet kaynağı (`https://nuget.devexpress.com/...`) tanımlı olmalıdır. Yalnızca web sitesi için DevExpress gerekmez.

### Masaüstü uygulaması
```powershell
dotnet run --project RentACar
```
İlk açılışta `rentacar.db`, `%LocalAppData%\TaysiRentACar` klasöründe otomatik oluşturulur ve örnek veriler (araçlar, kategoriler, müşteriler) eklenir. Web sitesi de aynı dosyayı kullanır.

### Web sitesi
```powershell
dotnet run --project RentACar.Web
```
Ardından tarayıcıda <http://localhost:5287> adresini açın. Kolay yol: proje kökündeki **`web-baslat.bat`** dosyasına çift tıklayın (siteyi başlatır, tarayıcıyı açar).

## Başka bilgisayarda çalıştırma

### 1. Kaynak koddan açma (geliştirme için)

| Gereken | Sürüm |
|---|---|
| Windows | 10 veya 11 (64 bit) |
| Visual Studio | 2026 ya da 2022 (17.12 ve sonrası), **.NET masaüstü geliştirme** iş yükü kurulu |
| .NET SDK | 9.0 (`dotnet --list-sdks` ile görülür) |
| DevExpress WinForms | **26.1.5** (lisanslı ya da deneme sürümü). Sürüm `RentACar/RentACar.csproj` içindekiyle aynı olmalıdır |

1. DevExpress 26.1'i kurun. Kurulum, paketleri bilgisayara koyar ve "DevExpress 26.1 Local" adlı NuGet kaynağını ekler. `dotnet nuget list source` çıktısında bu kaynak yoksa elle ekleyin:
   ```powershell
   dotnet nuget add source "C:\Program Files\DevExpress 26.1\Components\System\Components\Packages" -n "DevExpress 26.1 Local"
   ```
2. Repoyu indirin: `git clone <repo adresi>`
3. `RentACar.sln` dosyasını Visual Studio'da açın, `RentACar` projesini başlangıç projesi yapın ve F5'e basın. İlk derlemede paketler indiği için internet gerekir.

### 2. Kurulum dosyasıyla kurma (yalnızca kullanmak için)

Bu yolda hedef bilgisayarda Visual Studio, .NET ya da DevExpress **gerekmez**; hepsi kurulum dosyasının içindedir. 64 bit Windows 10 (1607 ve sonrası) ya da Windows 11 yeterlidir.

**Kurulum dosyasını hazırlama** (geliştirme bilgisayarında, proje kökünde, PowerShell):
```powershell
# Bir kez: Inno Setup 6 kurulur
winget install --id JRSoftware.InnoSetup -e --scope user

# 1. Uygulama yayınlanır (klasör önceden varsa içini boşaltın)
dotnet publish RentACar -c Release -r win-x64 --self-contained -p:DebugType=none -o C:\Yayin\RentACar-x64

# 2. Kurulum dosyası üretilir: C:\Yayin\Kurulum\TaysiRentACar-Kurulum.exe
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" kurulum\TaysiRentACar.iss
```
Yayın klasörü ve üretilen `.exe` repoya eklenmez; betik `kurulum/TaysiRentACar.iss` dosyasındadır.

**Diğer bilgisayarda kurma:**
1. `TaysiRentACar-Kurulum.exe` dosyasını kopyalayıp çift tıklayın. Yönetici izni istemez.
2. Dosya imzasız olduğu için Windows "Bilgisayarınızı korudu" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.
3. Adımları izleyin; Başlat menüsüne ve istenirse masaüstüne **TAYŞİ Rent a Car** kısayolu eklenir.
4. İlk açılışta yönetici hesabını oluşturun.

**Kaldırma:** Ayarlar → Uygulamalar → Yüklü uygulamalar → TAYŞİ Rent a Car → Kaldır. Kayıtlarınız (`%LocalAppData%\TaysiRentACar`) silinmez; yeniden kurunca kaldığı yerden devam eder.

> DevExpress deneme sürümüyle derlenen uygulama, açılışta DevExpress'in deneme uyarısını gösterebilir.

### Dosyalar nerede?

Program klasörüne hiçbir şey yazılmaz; her Windows kullanıcısının verisi kendi klasöründedir:

| Dosya | Yer |
|---|---|
| Veritabanı | `%LocalAppData%\TaysiRentACar\rentacar.db` |
| Tema seçimi | `%LocalAppData%\TaysiRentACar\tema-v2.txt` |
| Hata günlükleri (30 gün saklanır) | `%LocalAppData%\TaysiRentACar\Gunluk\` |

- Eski sürümde veritabanı `.exe` dosyasının yanındaydı. Yeni konumda veritabanı yoksa ilk açılışta oradan kopyalanır; eski dosya silinmez.
- Kayıtları başka bilgisayara taşımak için uygulama kapalıyken `rentacar.db` dosyasını aynı klasöre kopyalayın.
- İnternet ya da `GEMINI_API_KEY` yoksa uygulama yine açılır; Araç Asistanı kural tabanlı çalışır.
- Ekran: 1366×768'den 4K'ya kadar, %100–%150 ölçekte çalışacak şekilde tasarlanmıştır.

## Yapay zekâ özelliği: Araç Asistanı

- **Masaüstü:** Ribbon'da **Yapay Zekâ → Araç Asistanı**. **Web:** menüde **Akıllı Asistan**.
- İhtiyacınızı yazıp tarih aralığını seçtiğinizde en uygun en fazla 3 araç, gerekçesi ve tahmini toplam fiyatıyla listelenir.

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

Varsayılan model `gemini-3.8-flash`'tır; `GEMINI_MODEL` ortam değişkeniyle değiştirilebilir. Model bulunamazsa (404) ya da meşgulse (429/500/503/504, zaman aşımı) sırayla yedek modeller denenir; ekranda "Motor: Gemini (model adı)" yazar.

### Anahtar yoksa ne olur?

Uygulama yine çalışır. Anahtar tanımlı değilse ya da Gemini hata verirse **kural tabanlı yedek motor** otomatik devreye girer. Bu motor kişi sayısı, bagaj, bütçe, vites ve yakıt tercihine göre araçları puanlar. Hangi motorun kullanıldığı ekranda yazar (**Gemini** / **Kural tabanlı**).

### Gemini'ye hangi bilgiler gider?

Yalnızca müsait araçların bilgileri (plaka, marka, model, kategori, yakıt, vites, koltuk, bagaj, günlük ücret), yazdığınız istek ve kiralama gün sayısı. Müşteri kayıtlarından hiçbir bilgi gönderilmez. İstek kutusuna kişisel bilgi yazmayın: ücretsiz katmanda gönderilen içerik Google tarafından ürünlerini geliştirmek için kullanılabilir.
Toplam fiyatı yapay zekâ değil, uygulamanın kendi fiyat hesaplayıcısı (`IFiyatHesaplayici`) hesaplar.

## Geliştirme notu

Bu proje, geliştirme sürecinde yapay zekâ aracı **Claude Code** (Anthropic) yardımıyla hazırlanmıştır; proje kuralları `CLAUDE.md` dosyasındadır.
