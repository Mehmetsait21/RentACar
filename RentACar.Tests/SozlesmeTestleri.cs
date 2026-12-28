using RentACar.Business;
using RentACar.DataAccess;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>PDF sözleşmeye giden bilgiler: TC maskeli mi, şube adı ve tutarlar doğru mu, iptalde reddediliyor mu?</summary>
    [Collection("Veritabanı")]
    public class SozlesmeTestleri : IClassFixture<GeciciVeritabani>
    {
        private readonly RentACarDbContext _ctx;
        private readonly KiralamaServisi _servis;

        public SozlesmeTestleri(GeciciVeritabani _)
        {
            _ctx = new RentACarDbContext();
            _servis = new KiralamaServisi(_ctx);
        }

        private Entities.Kiralama Kirala(int kacGunSonra)
        {
            var musteri = _ctx.Musteriler.First(m => m.Ad == "Ahmet");
            var arac = _ctx.Araclar.First(a => a.Plaka == "34 GHJ 423");   // Lüks
            return _servis.KiralamaBaslat(new KiralamaIstegi
            {
                MusteriId = musteri.Id, AracId = arac.Id,
                Baslangic = DateTime.Today.AddDays(kacGunSonra), Bitis = DateTime.Today.AddDays(kacGunSonra + 3),
                GuvencePaketiId = _ctx.GuvencePaketleri.First(g => g.Ad == "Standart Güvence").Id,
                AlisSubesi = "istanbul-kadikoy"
            });
        }

        [Fact]
        public void Sozlesmede_TC_maskeli_sube_adi_ve_tutarlar_dogru()
        {
            var k = Kirala(20);
            SozlesmeBilgisi s = _servis.SozlesmeBilgisiGetir(k.Id);

            Assert.Equal("100******46", s.TcMaskeli);
            Assert.DoesNotContain("10000000146", s.ToString());   // açık numara hiçbir alanda yok
            Assert.Equal(k.RezervasyonNo, s.RezervasyonNo);
            Assert.Contains("Kadıköy", s.AlisSubesi);
            Assert.Equal(s.AlisSubesi, s.IadeSubesi);
            Assert.Equal(10000m, s.Muafiyet);                     // Lüks kategoride 5.000'in 2 katı
            Assert.Equal(k.ToplamUcret, s.Fiyat.Toplam);          // döküm toplamı kayıtlı tutarla aynı
            Assert.Equal(s.Toplam - s.Odenen, s.Kalan);
        }

        [Fact]
        public void Iptal_edilmis_kiralamaya_sozlesme_verilmez()
        {
            var k = Kirala(40);
            _servis.IptalEt(k.Id);
            Assert.Throws<IsKuraliException>(() => _servis.SozlesmeBilgisiGetir(k.Id));
        }
    }
}
