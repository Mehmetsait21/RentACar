using RentACar.Entities;

namespace RentACar.DataAccess
{
    /// <summary>
    /// Uygulama ilk açıldığında veritabanını oluşturur ve örnek veri ekler.
    /// static: nesne oluşturmadan VeritabaniBaslatici.Baslat() diye çağrılır.
    /// </summary>
    public static class VeritabaniBaslatici
    {
        public static void Baslat()
        {
            using var context = new RentACarDbContext();

            // rentacar.db dosyası ve tablolar yoksa oluştur, varsa dokunma
            context.Database.EnsureCreated();

            // Daha önce veri eklenmişse tekrar ekleme
            if (context.Kategoriler.Any())
                return;

            OrnekVeriEkle(context);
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
                              EhliyetNo = "A123456", EhliyetTarihi = new DateTime(2015, 6, 10) },
                new Musteri { TCKimlikNo = "20000000246", Ad = "Ayşe", Soyad = "Demir",
                              Telefon = "0542 222 33 44", Eposta = "ayse.demir@example.com",
                              EhliyetNo = "B234567", EhliyetTarihi = new DateTime(2018, 3, 22) },
                new Musteri { TCKimlikNo = "30000000346", Ad = "Mehmet", Soyad = "Kaya",
                              Telefon = "0555 333 44 55",
                              EhliyetNo = "C345678", EhliyetTarihi = new DateTime(2012, 9, 5) },
                new Musteri { TCKimlikNo = "40000000446", Ad = "Zeynep", Soyad = "Çelik",
                              Telefon = "0505 444 55 66", Eposta = "zeynep.celik@example.com",
                              EhliyetNo = "D456789", EhliyetTarihi = new DateTime(2020, 1, 15) },
                new Musteri { TCKimlikNo = "50000000546", Ad = "Can", Soyad = "Öztürk",
                              Telefon = "0533 555 66 77", Eposta = "can.ozturk@example.com",
                              EhliyetNo = "E567890", EhliyetTarihi = new DateTime(2016, 11, 30) }
            };

            // Araçlar eklenince bağlı kategoriler de otomatik eklenir
            context.Araclar.AddRange(araclar);
            context.Musteriler.AddRange(musteriler);
            context.SaveChanges();
        }
    }
}
