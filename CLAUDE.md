# CLAUDE.md — Rent a Car (Araç Kiralama) Projesi

Bu proje, Nesne Tabanlı Programlama dersi dönem projesidir: bir "Rent a Car" (araç kiralama) masaüstü uygulaması.
Aşağıdaki kurallar bu repoda yapılan her değişiklik için geçerlidir.

## Dil ve Ortam
- Dil: C#
- Platform: Windows Forms (.NET) — mevcut hedef: `net9.0-windows`
- IDE: Visual Studio 2026
- Çözüm dosyası: `RentACar.sln`, proje: `RentACar/RentACar.csproj`

## Arayüz (DevExpress ZORUNLU)
- Tüm arayüz DevExpress WinForms bileşenleriyle yapılır. Paketler **NuGet** üzerinden eklenir.
- Formlar `XtraForm`'dan türer (standart `Form` değil).
- Listeler için `GridControl` (+ `GridView`) kullanılır.
- Form düzeni için `LayoutControl` kullanılır.
- Ana menü için `RibbonControl` ya da `AccordionControl` kullanılır.
- Kullanıcı mesajları için `XtraMessageBox` kullanılır (`MessageBox` değil).
- Standart WinForms kontrolleri (TextBox, Button, DataGridView vb.) tek başına kullanılmaz; DevExpress karşılıkları tercih edilir (`TextEdit`, `SimpleButton`, `LookUpEdit`, `DateEdit` vb.).

### Yönetim sayfaları
- Kiralamalar, Müşteriler ve Kategoriler `YonetimSayfasi<TSatir>` temelinden türer (`RentACar/UI/YonetimSayfasi.cs`); yeni yönetim sayfası da ondan türetilir. Detay `DetayPaneli`, küçük pencereler `KucukIslemFormu`, Excel `ExcelAktarici` ile yapılır.
- DevExpress HTML/CSS şablonlarında `width`/`height` padding ve border'ı içermez (`box-sizing` desteklenmez); bunlar elle düşülür.

- DevExpress CSS'i bitişik seçiciyi (`.durum.kirada`) uygulamaz; ek sınıf tek başına yazılır (`.kirada`). Şablona ve LabelControl'e metin yazarken `HtmlEncode` kullanılmaz (Türkçe harfler bozulur).
- Araç durumu renkleri her yerde aynıdır: Müsait yeşil, Kirada kırmızı, Bakımda turuncu (`DurumGorunumu.AracRengi`).

### Ekran boyutu ve ölçek (DPI)
- Uygulama PerMonitorV2'dir. Boyutlar 96 DPI'ya göre yazılır; her form kurulumunun sonunda `Olcek.Uygula(this)` çağrılır. Sonradan eklenen kontroller `Olcek.Buyut(...)`, `Resize`/çizim içindeki sayılar `Olcek.Px(...)` ile ölçeklenir. TileView öğe boyutu ve HTML/CSS px değerleri kendiliğinden ölçeklenir; onlara `Olcek.Mantiksal(...)` ile 96 DPI değeri verilir.
- Pencereler `PencereYerlesimi` kullanır (`EkraniKapla`, `EkranaSigdir`). Yan yana kartlar `KartIzgarasi`, düğme satırları `IkiYanliSatir` ile dizilir; en dar pencere 1024×600'dür.

### Dosya yolları ve günlük
- Yazılan her dosya `UygulamaYollari` üzerinden `%LocalAppData%\TaysiRentACar` altına gider; program klasörüne yazılmaz, kodda sabit yol kullanılmaz. Denemede `TAYSI_VERI_KLASORU` ortam değişkeniyle başka klasör verilir.
- Yakalanmayan hatalar `HataYakalayici`'ya düşer, `Gunluk` ile yazılır (anahtar ve kişisel bilgiler yıldızlanır).

## Veritabanı
- SQLite + Entity Framework Core.
- **Microsoft Access kullanmak yasaktır.**

## Mimari (Katmanlı Yapı)
Proje aşağıdaki klasörlere ayrılır:
- `Entities/` — veri sınıfları (ör. Arac, Musteri, Kiralama). Hepsi `BaseEntity`'den türer.
- `DataAccess/` — `DbContext`, `IRepository<T>` arayüzü ve generic repository.
- `Business/` — iş kuralları ve doğrulamalar (ör. aracın müsait olup olmadığı, ücret hesabı).
- `UI/` — DevExpress formları. UI doğrudan `DbContext`'e erişmez; Business katmanını kullanır.

## OOP Gereksinimleri (demoda görünür olmalı)
- **Kapsülleme:** alanlar `private`, erişim property'ler üzerinden; property `set` içinde doğrulama yapılır (ör. boş plaka, negatif ücret engellenir).
- **Kalıtım:** tüm entity'ler ortak `BaseEntity` sınıfından türer (Id, oluşturulma tarihi vb.).
- **Interface:** `IRepository<T>` arayüzü tanımlanır.
- **Generic:** `Repository<T> : IRepository<T> where T : BaseEntity` şeklinde generic repository yazılır.
- **Koleksiyonlar:** `List<T>`, `IEnumerable<T>`, LINQ sorguları kullanılır.
- **Hata yönetimi:** `try/catch` blokları görünür biçimde kullanılır; hatalar kullanıcıya `XtraMessageBox` ile Türkçe gösterilir.

## Dil Kuralları
- Arayüz metinleri ve kullanıcıya gösterilen tüm mesajlar **Türkçe** olur.
- Kodlara kısa, açıklayıcı **Türkçe yorumlar** yazılır; öğrenci demoda kodu anlatacaktır. Yorumlar "ne" ve "neden"i sade dille açıklar.

## Yapay Zekâ Özelliği (Araç Asistanı)
- Kod: `RentACar.Core/Business/Oneri/` — `IAracOneriServisi`, `GeminiOneriServisi`, `KuralTabanliOneriServisi`, `OneriServisiSecici`. Masaüstü ve web aynı servisi kullanır.
- API anahtarı yalnızca `GEMINI_API_KEY` **ortam değişkeninden** okunur; koda, ayar dosyasına veya repoya yazılmaz.
  - Windows'ta: `setx GEMINI_API_KEY "anahtar"` (ardından Visual Studio / terminal yeniden açılır).
  - Model `GEMINI_MODEL` ile değiştirilebilir (varsayılan `gemini-3.8-flash`).
  - Son çalışan model 10 dakika hatırlanır ve ilk o denenir; her denemenin süresi 5 sn ile sınırlıdır, Gemini 3 modellerinde düşünme düzeyi `low` gönderilir. Denemelerin süresi ve kodu `SonDenemeler`de tutulur (anahtar asla yazılmaz).
  - Model bulunamazsa (404) ya da meşgulse (429/500/503/504, zaman aşımı) sırayla yedek modeller denenir (varsayılan liste: `gemini-3.8-flash`, `gemini-3.6-flash`, `gemini-3.5-flash-lite`, `gemini-3.1-flash-lite`; `GEMINI_MODEL` verilirse o başa eklenir). Hepsi başarısızsa kural tabanlı motora geçilir; ekranda "Motor: Gemini (model adı)" yazar.
- Anahtar yoksa ya da API hata verirse **kural tabanlı yedek motor** otomatik devreye girer; ekranda hangi motorun kullanıldığı yazar.
- Gemini'ye müşteri kişisel verisi gönderilmez; toplam fiyat `IFiyatHesaplayici` ile uygulamada hesaplanır.

## Güvenlik
- API anahtarları, parolalar ve bağlantı dizeleri repoya **girmez**.
- Bu tür bilgiler ayrı dosyalarda tutulur (ör. `appsettings.Local.json`, `secrets.json`, `.env`) ve `.gitignore` ile hariç tutulur.
- SQLite veritabanı dosyaları (`*.db`, `*.sqlite`) repoya eklenmez.

## Git Kuralları
- Her küçük özellik bittiğinde **Türkçe, anlamlı** bir commit atılır.
  - Örnek: `Araç entity'si ve doğrulamaları eklendi`, `Müşteri listesi GridControl ile gösterildi`
- `bin/`, `obj/`, `.vs/` gibi derleme çıktıları commit'lenmez.

## Giriş Sistemi ve Roller
- Üç oturum türü vardır: `YoneticiOturumu`, `MusteriOturumu`, `MisafirOturumu` (`RentACar.Core/Business/Oturum/`, ortak arayüz `IOturum`). Hangi menüyü göreceğine ve hangi işlemi yapabileceğine her oturum kendisi karar verir; arayüz rol kontrolü yazmaz, oturuma sorar (`MenuGorebilir`, `Yapabilir`).
- Hesaplar `Kullanicilar` tablosunda tutulur. Parolalar `ParolaGuvenligi` ile PBKDF2 + tuz kullanılarak özetlenir; düz metin parola hiçbir yere (kod, ayar, repo, veritabanı) yazılmaz.
- `Kullanicilar` tablosu eski veritabanlarında `VeritabaniBaslatici` içinde `CREATE TABLE IF NOT EXISTS` ile oluşturulur (EnsureCreated var olan veritabanına yeni tablo eklemez).
- Veritabanında yönetici yoksa uygulama açılışta "Yönetici Hesabı Oluştur" ekranını gösterir. Yönetici hesabı uygulama içinden başka yolla açılmaz.
- Araç fotoğrafları `RentACar.Web/wwwroot/images/araclar/` içinde, plakaya göre adlandırılmış, 16:10 oranındadır; kaynakları `KAYNAKLAR.md` dosyasındadır.
- Kampanya ve şube verileri `RentACar.Core/Data/*.json` dosyalarında (derlemeye gömülü) tutulur; web ve masaüstü `KampanyaServisi` / `SubeServisi` (`RentACar.Core/Business/Vitrin/`) üzerinden okur. Veritabanı şemasına dokunmaz.
- Veritabanı şema sürümü `VeritabaniBaslatici.SemaSurumu` sabitindedir (SQLite `PRAGMA user_version`). Sürüm eskiyse `rentacar.db` tarihli yedek adıyla (`rentacar.yedek-YYYYMMDD-HHmmss.db`) yeniden adlandırılır ve yeni şemayla temiz bir veritabanı oluşturulur. Tablo/sütun eklenince sürüm artırılır.
- Kiralama Sihirbazı (`RentACar/UI/KiralamaSihirbaziForm*.cs`, "Kirala" menüsü): 5 adım (Tarih ve Şube → Araç → Güvence ve Ekstralar → Sürücü → Özet ve Onay) + başarı ekranı. Yönetici ve müşteri aynı sihirbazı kullanır; araç kartı/detay "Kirala" ve Ana Sayfa "Müsait Araçları Göster" ön seçimlerle bu sihirbazı açar. Tüm kurallar iş katmanında: `KiralamaKurallari` (poliçe, sürücü yaşı/ehliyeti), `KampanyaKoduDogrulayici`, `KiralamaServisi.KiralamaBaslat(KiralamaIstegi)`.
- Fiyat: mevcut `IFiyatHesaplayici` değişmez; `FiyatDokumuFabrikasi` Decorator zincirini kurar (kampanya → güvence → ek hizmet) ve kalem kalem `FiyatDokumu` döndürür. Testler: `RentACar.Tests` (xUnit), `dotnet test RentACar.Tests`.
- Ödeme (demo): `RentACar.Core/Business/Odemeler/` — `IOdemeYontemi` (`NakitOdeme`, `KartOdeme`, `HavaleOdeme`), seçim `OdemeYontemiFabrikasi` ile. `KartOdemeForm` sihirbazın son adımından ve Ödeme Al penceresinden açılır; banka `DemoBanka` ile taklit edilir. Kart no, son kullanma ve CVV hiçbir yere (veritabanı, günlük, PDF) yazılmaz; `KartBilgisi` entity değildir ve işlem bitince temizlenir. Kiralama ve ödeme `KiralamaBaslat(istek, odemeYontemi)` içinde tek transaction ile kaydedilir.
- PDF sözleşme: `KiralamaServisi.SozlesmeBilgisiGetir` (TC maskeli bilgi) → `SozlesmeRaporu` (XtraReports, A4) → `SozlesmeOnizlemeForm`. Şart metinlerinin tek kaynağı `KiralamaSartlari`dır.
- Demo verileri: `DemoVeriServisi` (25 kiralama, 10 uydurma müşteri); düğmesi yönetici Ana Sayfa'sındadır, `Islem.DemoVeriYukle` yetkisi ister, demo müşterilerinin TC numaraları kayıtlıysa yeniden yüklemez.
