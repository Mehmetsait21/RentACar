using RentACar.Business;
using RentACar.DataAccess;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>İptal ve teslimden sonra aracın durumu: dışarıdaki araç "Kirada", bakımdaki "Bakımda" kalır, engel yoksa "Müsait" olur.</summary>
    [Collection("Veritabanı")]   // veritabanı yolu ortaktır: bu gruptaki sınıflar paralel değil sırayla çalışır
    public class AracDurumuTestleri : IClassFixture<GeciciVeritabani>, IDisposable
    {
        private static int _sira = 100;
        private readonly RentACarDbContext _ctx = new();
        private readonly KiralamaServisi _servis;
        private readonly int _musteriId;

        public AracDurumuTestleri(GeciciVeritabani _)
        {
            _servis = new KiralamaServisi(_ctx);
            _musteriId = _ctx.Musteriler.First().Id;
        }

        public void Dispose() => _ctx.Dispose();

        // Her test kendi aracını kullanır; böylece testler birbirini etkilemez
        private Arac YeniArac(AracDurumu durum)
        {
            var arac = new Arac
            {
                Plaka = $"34 TST {++_sira}", Marka = "Deneme", Model = "Araç", Yil = 2023, GunlukUcret = 1000, Kilometre = 1000,
                KategoriId = _ctx.Kategoriler.First().Id, Durum = durum
            };
            _ctx.Araclar.Add(arac);
            _ctx.SaveChanges();
            return arac;
        }

        // Günler bugüne göredir: -2 = iki gün önce, 5 = beş gün sonra
        private Kiralama Kirala(Arac arac, int baslangic, int bitis)
        {
            var k = new Kiralama
            {
                AracId = arac.Id, MusteriId = _musteriId, ToplamUcret = 1000,
                BaslangicTarihi = DateTime.Today.AddDays(baslangic), BitisTarihi = DateTime.Today.AddDays(bitis)
            };
            _ctx.Kiralamalar.Add(k);
            _ctx.SaveChanges();
            return k;
        }

        // Bellekteki nesneye değil, veritabanına yazılan değere bakılır
        private static AracDurumu KayitliDurum(Arac arac)
        {
            using var ctx = new RentACarDbContext();
            return ctx.Araclar.Single(a => a.Id == arac.Id).Durum;
        }

        [Theory]
        [InlineData(-2, 2)]    // müşteride, süresi dolmadı
        [InlineData(-5, -1)]   // iadesi gecikti, araç hâlâ dışarıda
        public void Kiradaki_aracin_ileri_tarihli_rezervasyonu_iptal_edilirse_Kirada_kalir(int baslangic, int bitis)
        {
            Arac arac = YeniArac(AracDurumu.Kirada);
            Kirala(arac, baslangic, bitis);
            Kiralama ileri = Kirala(arac, 10, 12);

            _servis.IptalEt(ileri.Id);

            Assert.Equal(KiralamaDurumu.Iptal, ileri.Durum);
            Assert.Equal(AracDurumu.Kirada, KayitliDurum(arac));
        }

        [Fact]
        public void Bakimdaki_aracin_rezervasyonu_iptal_edilirse_Bakimda_kalir()
        {
            Arac arac = YeniArac(AracDurumu.Bakimda);
            _servis.IptalEt(Kirala(arac, 10, 12).Id);
            Assert.Equal(AracDurumu.Bakimda, KayitliDurum(arac));
        }

        [Fact]
        public void Baska_kiralamasi_olmayan_aracin_kiralamasi_iptal_edilirse_Musait_olur()
        {
            Arac arac = YeniArac(AracDurumu.Kirada);   // bugün başlayan kiralama aracı "Kirada" yapmıştı
            _servis.IptalEt(Kirala(arac, 0, 2).Id);
            Assert.Equal(AracDurumu.Musait, KayitliDurum(arac));
        }

        [Fact]
        public void Teslimde_girilen_kilometre_hem_araca_hem_kiralamaya_yazilir()
        {
            Arac arac = YeniArac(AracDurumu.Kirada);
            Kiralama k = Kirala(arac, -3, 0);

            _servis.TeslimAl(k.Id, DateTime.Today, 1450);

            using var ctx = new RentACarDbContext();
            Assert.Equal(1450, ctx.Kiralamalar.Single(x => x.Id == k.Id).IadeKm);
            Assert.Equal(1450, ctx.Araclar.Single(a => a.Id == arac.Id).Kilometre);
        }

        [Theory]
        [InlineData(2, 2, 3000)]    // 2 gün x 1.000 ₺ x 1,5
        [InlineData(0, null, null)]
        public void Gec_iadenin_gunu_ve_ucreti_ayri_okunur(int gecGun, int? gun, int? ucret)
        {
            Arac arac = YeniArac(AracDurumu.Kirada);
            // Kira tutarı uygulamadaki hesaptan gelir; aradaki fark yalnızca gecikme ücretidir
            arac.KategoriId = _ctx.Kategoriler.Single(x => x.Ad == "Orta Sınıf").Id;
            Kiralama k = Kirala(arac, -5, -gecGun);
            k.ToplamUcret = _servis.KiralamaDokumuGetir(k.Id).KiraAraToplami;
            _ctx.SaveChanges();
            Assert.Null(_servis.IadeGecikmesiGetir(k));   // henüz iade edilmedi

            _servis.TeslimAl(k.Id, DateTime.Today, arac.Kilometre);

            IadeGecikmesi? gecikme = _servis.IadeGecikmesiGetir(k);
            Assert.Equal(gun, gecikme?.Gun);
            Assert.Equal(ucret, (int?)gecikme?.Ucret);
        }

        [Theory]
        [InlineData(AracDurumu.Kirada, 10, AracDurumu.Musait)]     // yalnızca ileri tarihli rezervasyon var: engel değil
        [InlineData(AracDurumu.Kirada, 0, AracDurumu.Kirada)]      // başka kiralama bugün başladı
        [InlineData(AracDurumu.Bakimda, 10, AracDurumu.Bakimda)]
        public void Teslim_alinan_aracin_durumu_ayni_kuralla_hesaplanir(AracDurumu once, int digerBaslangic, AracDurumu beklenen)
        {
            Arac arac = YeniArac(once);
            Kiralama biten = Kirala(arac, -3, -1);
            Kirala(arac, digerBaslangic, digerBaslangic + 2);

            _servis.TeslimAl(biten.Id, DateTime.Today, arac.Kilometre + 50);

            Assert.Equal(beklenen, KayitliDurum(arac));
        }
    }
}
