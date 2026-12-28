using Microsoft.EntityFrameworkCore;
using RentACar.Business;
using RentACar.Business.Odemeler;
using RentACar.DataAccess;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Kart alanlarının doğrulaması (veritabanı gerekmez).</summary>
    public class KartDogrulamaTestleri
    {
        private static readonly DateTime Bugun = new(2026, 12, 28);

        [Theory]
        [InlineData("4242424242424242", true)]
        [InlineData("4000000000000002", true)]    // reddedilen test kartı da biçim olarak geçerlidir
        [InlineData("4242424242424241", false)]   // son rakam yanlış
        [InlineData("4224424242424242", false)]   // iki rakam yer değiştirmiş
        [InlineData("424242424242424a", false)]
        [InlineData("", false)]
        public void Luhn_kontrolu(string numara, bool gecerli) => Assert.Equal(gecerli, KartDogrulayici.LuhnGecerli(numara));

        [Theory]
        [InlineData("4242 4242 4242 4242", true)]
        [InlineData("4242 4242 4242 4241", false)]
        [InlineData("4242 4242", false)]
        [InlineData("0000 0000 0000 0000", false)]
        public void Kart_numarasi(string numara, bool gecerli)
        {
            using var kart = new KartBilgisi("Deneme Kişi", numara, "12/30", "123");
            Assert.Equal(gecerli, KartDogrulayici.NumaraHatasi(kart) == null);
        }

        [Theory]
        [InlineData("11/26", false)]   // geçen ay
        [InlineData("12/26", true)]    // bu ay: ayın son gününe kadar geçerli
        [InlineData("01/27", true)]
        [InlineData("12/25", false)]
        [InlineData("13/30", false)]
        [InlineData("00/30", false)]
        [InlineData("1230", false)]
        [InlineData("", false)]
        public void Son_kullanma_tarihi(string tarih, bool gecerli)
        {
            using var kart = new KartBilgisi("Deneme Kişi", DemoBanka.TestKarti, tarih, "123");
            Assert.Equal(gecerli, KartDogrulayici.SonKullanmaHatasi(kart, Bugun) == null);
        }

        [Theory]
        [InlineData("123", true)]
        [InlineData("12", false)]
        [InlineData("1234", false)]
        [InlineData("12a", false)]
        public void Cvv_3_rakamdir(string cvv, bool gecerli)
        {
            using var kart = new KartBilgisi("Deneme Kişi", DemoBanka.TestKarti, "12/30", cvv);
            Assert.Equal(gecerli, KartDogrulayici.CvvHatasi(kart) == null);
        }

        [Fact]
        public void Kart_bilgisi_metne_cevrilmez_ve_islem_bitince_silinir()
        {
            var kart = new KartBilgisi("Deneme Kişi", DemoBanka.TestKarti, "12/30", "123");
            Assert.DoesNotContain("4242", kart.ToString());
            Assert.Null(KartDogrulayici.IlkHata(kart, Bugun));

            kart.Dispose();
            Assert.Empty(kart.AdSoyad);
            Assert.NotNull(KartDogrulayici.NumaraHatasi(kart));
            Assert.NotNull(KartDogrulayici.CvvHatasi(kart));
            Assert.NotNull(KartDogrulayici.SonKullanmaHatasi(kart, Bugun));
        }

        [Fact]
        public void Gunluk_kart_numarasini_yildizlar()
        {
            string metin = Gunluk.Temizle("kart 4242 4242 4242 4242 ve 4000000000000002");
            Assert.DoesNotContain("4242", metin);
            Assert.DoesNotContain("0002", metin);
        }

        [Theory]
        [InlineData(OdemeTipi.Nakit, typeof(NakitOdeme))]
        [InlineData(OdemeTipi.Kart, typeof(KartOdeme))]
        [InlineData(OdemeTipi.Havale, typeof(HavaleOdeme))]
        public void Fabrika_tipe_uygun_sinifi_uretir(OdemeTipi tip, Type beklenen)
        {
            IOdemeYontemi yontem = OdemeYontemiFabrikasi.Olustur(tip);
            Assert.IsType(beklenen, yontem);
            Assert.Equal(tip, yontem.Tip);
        }
    }

    /// <summary>Kartla ödemenin kayıtlara etkisi (gerçek SQLite ile).</summary>
    [Collection("Veritabanı")]
    public class KartOdemeTestleri : IDisposable
    {
        private readonly GeciciVeritabani _vt = new();   // her test kendi temiz veritabanıyla çalışır
        private readonly RentACarDbContext _ctx = new();
        private readonly KiralamaServisi _servis;

        public KartOdemeTestleri() => _servis = new KiralamaServisi(_ctx);

        public void Dispose()
        {
            _ctx.Dispose();
            _vt.Dispose();
        }

        private static KartBilgisi Kart(string numara) =>
            new("Deneme Kişi", numara, DateTime.Today.AddYears(2).ToString("MM'/'yy"), "123");

        private static IOdemeYontemi Kartla(string numara) => OdemeYontemiFabrikasi.Olustur(OdemeTipi.Kart, Kart(numara));

        // Bugün başlayan kiralama: araç durumunun değişip değişmediği de görülür
        private KiralamaIstegi Istek() => new()
        {
            MusteriId = _ctx.Musteriler.First(m => m.Ad == "Ahmet").Id,
            AracId = _ctx.Araclar.First(a => a.Plaka == "34 EFG 515").Id,
            Baslangic = DateTime.Today, Bitis = DateTime.Today.AddDays(3),
            EkHizmetIdleri = new[] { _ctx.EkHizmetler.First().Id }
        };

        // Kayıtlar, servisin belleğinden değil yeni bir bağlamla veritabanından okunur
        private static void HicbirKayitOlusmadi()
        {
            using var ctx = new RentACarDbContext();
            Assert.Empty(ctx.Kiralamalar);
            Assert.Empty(ctx.Odemeler);
            Assert.Empty(ctx.Set<KiralamaEkHizmet>());
            Assert.Equal(AracDurumu.Musait, ctx.Araclar.First(a => a.Plaka == "34 EFG 515").Durum);
        }

        [Fact]
        public void Basarili_kart_odemesinde_kalan_borc_sifir_olur()
        {
            var k = _servis.KiralamaBaslat(Istek(), Kartla(DemoBanka.TestKarti));

            using var ctx = new RentACarDbContext();
            Odeme odeme = Assert.Single(ctx.Odemeler.Where(o => o.KiralamaId == k.Id));
            Assert.Equal(OdemeTipi.Kart, odeme.OdemeTipi);
            Assert.Equal(k.ToplamUcret, odeme.Tutar);
            Assert.Equal(0m, new OdemeServisi(ctx).KalanBorcHesapla(k.Id));
        }

        [Fact]
        public void Reddedilen_kartta_kayit_olusmaz_ve_tekrar_denenebilir()
        {
            Assert.Throws<KartReddedildiException>(() => _servis.KiralamaBaslat(Istek(), Kartla(DemoBanka.ReddedilenTestKarti)));
            HicbirKayitOlusmadi();

            var k = _servis.KiralamaBaslat(Istek(), Kartla(DemoBanka.TestKarti));   // aynı servisle ikinci deneme
            Assert.Equal(0m, k.KalanBorc);
        }

        [Fact]
        public void Gecersiz_kart_ekran_atlansa_bile_reddedilir()
        {
            Assert.Throws<IsKuraliException>(() => _servis.KiralamaBaslat(Istek(), Kartla("4242 4242 4242 4241")));
            Assert.Throws<IsKuraliException>(() => _servis.KiralamaBaslat(Istek(), OdemeYontemiFabrikasi.Olustur(OdemeTipi.Kart)));
            HicbirKayitOlusmadi();
        }

        [Theory]
        [InlineData("INSERT ON Odemeler")]    // ödeme yazılamazsa kiralama da kalmamalı
        [InlineData("UPDATE ON Araclar")]     // araç güncellenemezse kiralama ve ödeme geri alınmalı
        public void Kayit_yarida_kalirsa_kiralama_ve_odeme_birlikte_geri_alinir(string olay)
        {
            _ctx.Database.ExecuteSqlRaw("CREATE TRIGGER deneme BEFORE " + olay + " BEGIN SELECT RAISE(ABORT, 'deneme'); END");
            Assert.ThrowsAny<Exception>(() => _servis.KiralamaBaslat(Istek(), Kartla(DemoBanka.TestKarti)));
            HicbirKayitOlusmadi();

            // Yarım kalan nesneler bağlamda kalmadıysa sonraki deneme sorunsuz ve tek kayıtla tamamlanır
            _ctx.Database.ExecuteSqlRaw("DROP TRIGGER deneme");
            _servis.KiralamaBaslat(Istek(), Kartla(DemoBanka.TestKarti));
            using var ctx = new RentACarDbContext();
            Assert.Single(ctx.Kiralamalar);
            Assert.Single(ctx.Odemeler);
        }

        [Fact]
        public void Odeme_verilmezse_borc_kalir_sonra_havale_ile_kapanir()
        {
            var k = _servis.KiralamaBaslat(Istek());
            var odemeler = new OdemeServisi(_ctx);
            Assert.Equal(k.ToplamUcret, odemeler.KalanBorcHesapla(k.Id));

            Assert.Throws<KartReddedildiException>(() => odemeler.OdemeEkle(k.Id, 100, Kartla(DemoBanka.ReddedilenTestKarti)));
            Assert.Empty(odemeler.Listele(k.Id));

            odemeler.OdemeEkle(k.Id, k.ToplamUcret, OdemeYontemiFabrikasi.Olustur(OdemeTipi.Havale));
            using var ctx = new RentACarDbContext();
            Assert.Equal(OdemeTipi.Havale, ctx.Odemeler.Single().OdemeTipi);   // metin olarak saklanır, geri okunur
            Assert.Equal(0m, odemeler.KalanBorcHesapla(k.Id));
        }

        [Fact]
        public void Kart_bilgisi_veritabani_dosyasina_yazilmaz()
        {
            _servis.KiralamaBaslat(Istek(), new KartOdeme(new KartBilgisi("Zzkartsahibi Deneme", DemoBanka.TestKarti, "11/39", "987")));
            _ctx.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE)");

            foreach (string dosya in Directory.GetFiles(_vt.Klasor))
            {
                using var akis = new FileStream(dosya, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var okuyucu = new StreamReader(akis, System.Text.Encoding.Latin1);
                string icerik = okuyucu.ReadToEnd();
                foreach (string gizli in new[] { "4242424242424242", DemoBanka.TestKarti, "11/39", "Zzkartsahibi" })
                    Assert.DoesNotContain(gizli, icerik);
            }
            // Ödeme tablosunda kart için sütun da yoktur
            Assert.Equal(new[] { "Id", "KiralamaId", "OdemeTarihi", "OdemeTipi", "OlusturmaTarihi", "Tutar" },
                _ctx.Model.FindEntityType(typeof(Odeme))!.GetProperties().Select(p => p.Name).Order());
        }
    }
}
