using RentACar.Business;
using RentACar.Business.Odemeler;
using RentACar.DataAccess;
using RentACar.Entities;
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
        public void Sozlesmede_odeme_tipi_ve_odenen_tutar_gorunur_kart_bilgisi_gorunmez()
        {
            var k = Kirala(60);
            Assert.Empty(_servis.SozlesmeBilgisiGetir(k.Id).Odemeler);

            var odemeler = new OdemeServisi(_ctx);
            var kart = new KartBilgisi("Deneme Kişi", DemoBanka.TestKarti, "11/39", "987");
            odemeler.OdemeEkle(k.Id, 1000m, OdemeYontemiFabrikasi.Olustur(OdemeTipi.Kart, kart));
            odemeler.OdemeEkle(k.Id, 500m, OdemeYontemiFabrikasi.Olustur(OdemeTipi.Havale));

            SozlesmeBilgisi s = _servis.SozlesmeBilgisiGetir(k.Id);
            Assert.Equal(new[] { (OdemeTipi.Kart, 1000m), (OdemeTipi.Havale, 500m) }, s.Odemeler.Select(o => (o.Tip, o.Tutar)));
            Assert.Equal(1500m, s.Odenen);
            Assert.Equal(s.Toplam - 1500m, s.Kalan);
            Assert.DoesNotContain("4242", string.Join(" ", s.Odemeler) + s);
        }

        [Fact]
        public void Teslim_alinan_kiralamanin_sozlesmesinde_iade_kilometresi_var()
        {
            var k = Kirala(0);
            Assert.Null(_servis.SozlesmeBilgisiGetir(k.Id).IadeKm);   // araç henüz müşteride

            int donusKm = k.AlisKm!.Value + 250;
            _servis.TeslimAl(k.Id, DateTime.Today, donusKm);
            Assert.Equal(donusKm, _servis.SozlesmeBilgisiGetir(k.Id).IadeKm);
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
