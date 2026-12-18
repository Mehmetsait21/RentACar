using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RentACar.Entities;

namespace RentACar.DataAccess
{
    /// <summary>
    /// Uygulama ilk açıldığında veritabanını oluşturur ve örnek veri ekler.
    /// static: nesne oluşturmadan VeritabaniBaslatici.Baslat() diye çağrılır.
    /// </summary>
    public static class VeritabaniBaslatici
    {
        /// <summary>
        /// Veritabanı şema sürümü. Tablolar/sütunlar değiştiğinde bu sayı artırılır; eski sürümlü veritabanı
        /// yedeklenip yeniden oluşturulur. (SQLite'ın "PRAGMA user_version" alanında saklanır.)
        /// 1 = ilk şema (sürüm yazılmamış eski dosyalar da 0 sayılır), 2 = sigorta, güvence, ek hizmet, hasar ve rezervasyon alanları.
        /// </summary>
        public const int SemaSurumu = 2;

        public static void Baslat()
        {
            // EnsureCreated var olan veritabanına yeni tablo/sütun eklemez; bu yüzden şema eskiyse dosya yedeklenir
            EskiSemayiYedekle();

            using var context = new RentACarDbContext();

            // rentacar.db dosyası ve tüm tablolar yoksa oluştur, varsa dokunma
            context.Database.EnsureCreated();
            SemaSurumunuYaz(context);

            // İlk kurulumda örnek veri eklenir; daha önce eklenmişse tekrar eklenmez
            if (!context.Kategoriler.Any())
                OrnekVeriEkle(context);

            // Eski veritabanlarında olmayan araçlar sonradan eklenir (var olan kayıtlara dokunulmaz)
            FiloyuGenislet(context);
            PoliceTarihleriniDoldur(context);
            GuvenceVeEkHizmetleriEkle(context);
        }

        /// <summary>
        /// Şema sürümü eski olan veritabanı dosyasını tarihli bir yedek adıyla yeniden adlandırır
        /// (ör. rentacar.yedek-20261218-153000.db); Baslat bundan sonra yeni şemayla temiz bir dosya oluşturur.
        /// Hiçbir veri silinmez: eski veriler yedek dosyada kalır.
        /// </summary>
        private static void EskiSemayiYedekle()
        {
            string yol = RentACarDbContext.VeritabaniYolu;
            if (!File.Exists(yol))
                return;   // dosya yok: zaten yeni oluşturulacak

            int surum;
            using (var baglanti = new SqliteConnection($"Data Source={yol};Pooling=False"))
            {
                baglanti.Open();
                using var komut = baglanti.CreateCommand();
                komut.CommandText = "PRAGMA user_version;";
                surum = Convert.ToInt32(komut.ExecuteScalar());
            }

            if (surum >= SemaSurumu)
                return;

            SqliteConnection.ClearAllPools();   // dosya kilidi kalmasın
            string klasor = Path.GetDirectoryName(yol) ?? AppContext.BaseDirectory;
            string ad = Path.GetFileNameWithoutExtension(yol);
            string yedekYolu = Path.Combine(klasor, $"{ad}.yedek-{DateTime.Now:yyyyMMdd-HHmmss}{Path.GetExtension(yol)}");
            File.Move(yol, yedekYolu);
        }

        private static void SemaSurumunuYaz(RentACarDbContext context)
        {
            // PRAGMA parametre almaz; SemaSurumu sabit bir sayıdır, dışarıdan değer gelmez
            context.Database.ExecuteSqlRaw($"PRAGMA user_version = {SemaSurumu};");
        }

        /// <summary>
        /// Poliçe/muayene tarihi hiç girilmemiş araçlara gerçekçi tarihler verir. Çoğu geçerlidir;
        /// 2 aracın kaskosu 30 gün içinde biter, 1 aracın trafik sigortası süresi geçmiştir.
        /// Tarihler plakadan türetilir (aynı araç her açılışta aynı değeri alır) ve bugüne göre hesaplanır.
        /// </summary>
        private static void PoliceTarihleriniDoldur(RentACarDbContext context)
        {
            DateTime bugun = DateTime.Today;
            var ozel = new Dictionary<string, (int Trafik, int Kasko, int Muayene)>
            {
                ["34 DEF 202"] = (200, 12, 300),    // kasko 12 gün sonra biter
                ["35 PRS 818"] = (150, 26, 240),    // kasko 26 gün sonra biter
                ["35 BCD 414"] = (-9, 140, 200)     // trafik sigortası 9 gün önce bitmiş
            };

            foreach (Arac a in context.Araclar.Where(x => x.TrafikSigortasiBitis == null && x.KaskoBitis == null && x.MuayeneBitis == null).ToList())
            {
                int tohum = a.Plaka.Sum(c => c);
                (int trafik, int kasko, int muayene) = ozel.TryGetValue(a.Plaka, out var o)
                    ? o
                    : (90 + tohum % 240, 60 + tohum % 270, 150 + tohum % 420);   // hepsi 30 günden uzak, geçerli
                a.TrafikSigortasiBitis = bugun.AddDays(trafik);
                a.KaskoBitis = bugun.AddDays(kasko);
                a.MuayeneBitis = bugun.AddDays(muayene);
            }
            context.SaveChanges();
        }

        /// <summary>Güvence paketlerini ve ek hizmetleri, tablo boşsa ekler.</summary>
        private static void GuvenceVeEkHizmetleriEkle(RentACarDbContext context)
        {
            if (!context.GuvencePaketleri.Any())
            {
                context.GuvencePaketleri.AddRange(
                    new GuvencePaketi
                    {
                        Ad = "Temel Güvence", GunlukUcret = 0, MuafiyetTutari = 20000, Sira = 1,
                        Aciklama = "Kira bedeline dahildir.",
                        Kapsamlar = "Zorunlu trafik sigortası;Kasko"
                    },
                    new GuvencePaketi
                    {
                        Ad = "Standart Güvence", GunlukUcret = 300, MuafiyetTutari = 5000, Sira = 2,
                        Aciklama = "Muafiyet düşer; lastik, cam ve far hasarı da kapsamdadır.",
                        Kapsamlar = "Zorunlu trafik sigortası;Kasko;Lastik, cam ve far hasarı"
                    },
                    new GuvencePaketi
                    {
                        Ad = "Tam Güvence", GunlukUcret = 550, MuafiyetTutari = 0, Sira = 3,
                        Aciklama = "Muafiyet yok; kişisel kaza sigortası, yol yardımı ve ikame araç dahildir.",
                        Kapsamlar = "Zorunlu trafik sigortası;Kasko;Lastik, cam ve far hasarı;Kişisel kaza sigortası;7/24 yol yardımı;İkame araç"
                    });
            }

            if (!context.EkHizmetler.Any())
            {
                context.EkHizmetler.AddRange(
                    new EkHizmet { Ad = "Ek Sürücü", GunlukUcret = 150, Aciklama = "Araca ikinci bir sürücü tanımlanır." },
                    new EkHizmet { Ad = "Çocuk Koltuğu", GunlukUcret = 100, Aciklama = "0-12 yaş için güvenli koltuk." },
                    new EkHizmet { Ad = "Navigasyon", GunlukUcret = 75, Aciklama = "Güncel haritalı navigasyon cihazı." },
                    new EkHizmet { Ad = "Kar Zinciri", GunlukUcret = 50, Aciklama = "Kışlık yollar için kar zinciri." });
            }
            context.SaveChanges();
        }

        /// <summary>
        /// Filoyu 24 araca tamamlar. Her araç plakasına bakılarak eklenir: plakası zaten varsa atlanır,
        /// böylece mevcut veriler bozulmaz ve metot her açılışta güvenle çalışır.
        /// </summary>
        private static void FiloyuGenislet(RentACarDbContext context)
        {
            // (Kategori, Plaka, Marka, Model, Yıl, Yakıt, Vites, Günlük ücret, Km, Durum)
            var yeniAraclar = new (string Kategori, string Plaka, string Marka, string Model, int Yil,
                YakitTipi Yakit, VitesTipi Vites, decimal Ucret, int Km, AracDurumu Durum)[]
            {
                ("Ekonomik", "34 HJK 111", "Hyundai", "i20", 2023, YakitTipi.Benzin, VitesTipi.Manuel, 1150, 18000, AracDurumu.Musait),
                ("Ekonomik", "06 LMN 212", "Dacia", "Sandero", 2023, YakitTipi.LPG, VitesTipi.Manuel, 950, 26000, AracDurumu.Musait),
                ("Ekonomik", "16 PRS 313", "Peugeot", "208", 2024, YakitTipi.Benzin, VitesTipi.Otomatik, 1300, 9000, AracDurumu.Musait),
                ("Ekonomik", "35 BCD 414", "Opel", "Corsa", 2022, YakitTipi.Benzin, VitesTipi.Manuel, 1100, 41000, AracDurumu.Musait),

                ("Orta Sınıf", "34 EFG 515", "Honda", "Civic", 2023, YakitTipi.Benzin, VitesTipi.Otomatik, 2000, 21000, AracDurumu.Musait),
                ("Orta Sınıf", "06 HJK 616", "Skoda", "Octavia", 2023, YakitTipi.Dizel, VitesTipi.Otomatik, 2100, 33000, AracDurumu.Musait),
                ("Orta Sınıf", "16 LMN 717", "Ford", "Focus", 2022, YakitTipi.Dizel, VitesTipi.Manuel, 1700, 62000, AracDurumu.Bakimda),
                ("Orta Sınıf", "35 PRS 818", "Renault", "Megane", 2023, YakitTipi.Dizel, VitesTipi.Otomatik, 1750, 28000, AracDurumu.Musait),

                ("SUV", "07 ABC 919", "Peugeot", "3008", 2023, YakitTipi.Dizel, VitesTipi.Otomatik, 2700, 24000, AracDurumu.Musait),
                ("SUV", "34 TUV 120", "Nissan", "Qashqai", 2022, YakitTipi.Benzin, VitesTipi.Otomatik, 2400, 39000, AracDurumu.Musait),
                ("SUV", "06 YZA 221", "Kia", "Sportage", 2024, YakitTipi.Hibrit, VitesTipi.Otomatik, 2900, 11000, AracDurumu.Musait),
                ("SUV", "35 DEF 322", "Toyota", "C-HR", 2023, YakitTipi.Hibrit, VitesTipi.Otomatik, 2500, 19000, AracDurumu.Musait),

                ("Lüks", "34 GHJ 423", "Mercedes-Benz", "E 200", 2024, YakitTipi.Benzin, VitesTipi.Otomatik, 5200, 7000, AracDurumu.Musait),
                ("Lüks", "06 KLM 524", "Audi", "A6", 2023, YakitTipi.Dizel, VitesTipi.Otomatik, 5000, 20000, AracDurumu.Musait),
                ("Lüks", "07 NPR 625", "Volvo", "XC90", 2023, YakitTipi.Hibrit, VitesTipi.Otomatik, 5500, 17000, AracDurumu.Musait),
                ("Lüks", "35 STU 726", "BMW", "X5", 2024, YakitTipi.Dizel, VitesTipi.Otomatik, 6200, 9500, AracDurumu.Musait)
            };

            // Tek sorguyla mevcut plakalar alınır; sadece olmayanlar eklenir
            var mevcutPlakalar = context.Araclar.Select(a => a.Plaka).ToHashSet();
            var kategoriler = context.Kategoriler.ToDictionary(k => k.Ad);

            foreach (var y in yeniAraclar)
            {
                if (mevcutPlakalar.Contains(y.Plaka))
                    continue;

                // Kategori silinmişse yeniden oluşturulur
                if (!kategoriler.TryGetValue(y.Kategori, out var kategori))
                    kategoriler[y.Kategori] = kategori = new Kategori { Ad = y.Kategori };

                context.Araclar.Add(new Arac
                {
                    Plaka = y.Plaka, Marka = y.Marka, Model = y.Model, Yil = y.Yil,
                    YakitTipi = y.Yakit, VitesTipi = y.Vites, GunlukUcret = y.Ucret,
                    Kilometre = y.Km, Durum = y.Durum, Kategori = kategori
                });
            }

            context.SaveChanges();
        }

        private static void OrnekVeriEkle(RentACarDbContext context)
        {
            // --- 4 kategori ---
            var ekonomik = new Kategori { Ad = "Ekonomik" };
            var ortaSinif = new Kategori { Ad = "Orta Sınıf" };
            var suv = new Kategori { Ad = "SUV" };
            var luks = new Kategori { Ad = "Lüks" };

            // --- 8 araç ---
            // Kategori nesnesi atanınca EF Core KategoriId'yi kendisi doldurur
            var araclar = new List<Arac>
            {
                new Arac { Plaka = "34 ABC 101", Marka = "Fiat", Model = "Egea", Yil = 2022,
                           YakitTipi = YakitTipi.Dizel, VitesTipi = VitesTipi.Manuel,
                           GunlukUcret = 1200, Kilometre = 45000, Kategori = ekonomik },
                new Arac { Plaka = "34 DEF 202", Marka = "Renault", Model = "Clio", Yil = 2023,
                           YakitTipi = YakitTipi.Benzin, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 1100, Kilometre = 22000, Kategori = ekonomik },
                new Arac { Plaka = "23 GHI 303", Marka = "Toyota", Model = "Corolla", Yil = 2023,
                           YakitTipi = YakitTipi.Hibrit, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 1800, Kilometre = 30000, Kategori = ortaSinif },
                new Arac { Plaka = "23 JKL 404", Marka = "Volkswagen", Model = "Passat", Yil = 2021,
                           YakitTipi = YakitTipi.Dizel, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 2200, Kilometre = 78000, Kategori = ortaSinif },
                new Arac { Plaka = "06 MNO 505", Marka = "Hyundai", Model = "Tucson", Yil = 2024,
                           YakitTipi = YakitTipi.Benzin, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 2600, Kilometre = 12000, Kategori = suv },
                new Arac { Plaka = "06 PRS 606", Marka = "Dacia", Model = "Duster", Yil = 2022,
                           YakitTipi = YakitTipi.LPG, VitesTipi = VitesTipi.Manuel,
                           GunlukUcret = 1600, Kilometre = 56000, Kategori = suv,
                           Durum = AracDurumu.Bakimda },
                new Arac { Plaka = "35 TUV 707", Marka = "BMW", Model = "520i", Yil = 2024,
                           YakitTipi = YakitTipi.Benzin, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 4500, Kilometre = 8000, Kategori = luks },
                new Arac { Plaka = "35 YZA 808", Marka = "Tesla", Model = "Model 3", Yil = 2024,
                           YakitTipi = YakitTipi.Elektrik, VitesTipi = VitesTipi.Otomatik,
                           GunlukUcret = 4000, Kilometre = 15000, Kategori = luks }
            };

            // --- 5 müşteri (kurgusal bilgiler) ---
            var musteriler = new List<Musteri>
            {
                new Musteri { TCKimlikNo = "10000000146", Ad = "Ahmet", Soyad = "Yılmaz",
                              Telefon = "0532 111 22 33", Eposta = "ahmet.yilmaz@example.com",
                              EhliyetNo = "A123456", EhliyetTarihi = new DateTime(2015, 6, 10), DogumTarihi = new DateTime(1988, 4, 12) },
                new Musteri { TCKimlikNo = "20000000246", Ad = "Ayşe", Soyad = "Demir",
                              Telefon = "0542 222 33 44", Eposta = "ayse.demir@example.com",
                              EhliyetNo = "B234567", EhliyetTarihi = new DateTime(2018, 3, 22), DogumTarihi = new DateTime(1995, 9, 3) },
                new Musteri { TCKimlikNo = "30000000346", Ad = "Mehmet", Soyad = "Kaya",
                              Telefon = "0555 333 44 55",
                              EhliyetNo = "C345678", EhliyetTarihi = new DateTime(2012, 9, 5), DogumTarihi = new DateTime(1983, 1, 20) },
                new Musteri { TCKimlikNo = "40000000446", Ad = "Zeynep", Soyad = "Çelik",
                              Telefon = "0505 444 55 66", Eposta = "zeynep.celik@example.com",
                              EhliyetNo = "D456789", EhliyetTarihi = new DateTime(2020, 1, 15), DogumTarihi = new DateTime(1999, 6, 18) },
                new Musteri { TCKimlikNo = "50000000546", Ad = "Can", Soyad = "Öztürk",
                              Telefon = "0533 555 66 77", Eposta = "can.ozturk@example.com",
                              EhliyetNo = "E567890", EhliyetTarihi = new DateTime(2016, 11, 30), DogumTarihi = new DateTime(1992, 12, 1) }
            };

            // Araçlar eklenince bağlı kategoriler de otomatik eklenir
            context.Araclar.AddRange(araclar);
            context.Musteriler.AddRange(musteriler);
            context.SaveChanges();
        }
    }
}
