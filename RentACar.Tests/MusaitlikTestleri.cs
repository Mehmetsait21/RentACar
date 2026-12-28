using RentACar.Business;
using RentACar.DataAccess;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Müsait araç sayısı her ekranda aynı hesaptan gelir: bakımdaki, kiradaki ve belgesi geçmiş araç müsait sayılmaz.</summary>
    [Collection("Veritabanı")]   // veritabanı yolu ortaktır: bu gruptaki sınıflar paralel değil sırayla çalışır
    public class MusaitlikTestleri : IClassFixture<GeciciVeritabani>, IDisposable
    {
        private static int _sira = 500;
        private readonly RentACarDbContext _ctx = new();
        private readonly AracServisi _araclar;

        public MusaitlikTestleri(GeciciVeritabani _) => _araclar = new AracServisi(_ctx);

        public void Dispose() => _ctx.Dispose();

        private int AnaSayfaSayisi => new AnaSayfaServisi(_ctx).OzetGetir().MusaitArac;
        private int KategoriToplami => new KategoriServisi(_ctx).OzetListele().Sum(k => k.MusaitSayisi);

        private Arac YeniArac(AracDurumu durum = AracDurumu.Musait, Action<Arac>? ayarla = null)
        {
            var arac = new Arac
            {
                Plaka = $"34 MST {++_sira}", Marka = "Deneme", Model = "Araç", Yil = 2023, GunlukUcret = 1000, Kilometre = 1000,
                KategoriId = _ctx.Kategoriler.First().Id, Durum = durum
            };
            ayarla?.Invoke(arac);
            _ctx.Araclar.Add(arac);
            _ctx.SaveChanges();
            return arac;
        }

        // Günler bugüne göredir: -2 = iki gün önce, 5 = beş gün sonra
        private void Kirala(Arac arac, int baslangic, int bitis)
        {
            _ctx.Kiralamalar.Add(new Kiralama
            {
                AracId = arac.Id, MusteriId = _ctx.Musteriler.First().Id, ToplamUcret = 1000,
                BaslangicTarihi = DateTime.Today.AddDays(baslangic), BitisTarihi = DateTime.Today.AddDays(bitis)
            });
            _ctx.SaveChanges();
        }

        private bool AralikListesinde(Arac arac, int baslangic, int bitis) =>
            _araclar.MusaitAraclariListele(DateTime.Today.AddDays(baslangic), DateTime.Today.AddDays(bitis)).Any(a => a.Id == arac.Id);

        // Üç yer de aynı sayıyı vermeli; eklenen araç bu sayıyı beklenen kadar değiştirmeli
        private void SayiDegisimi(int beklenen, Action islem)
        {
            int once = AnaSayfaSayisi;
            islem();
            Assert.Equal(once + beklenen, AnaSayfaSayisi);
            Assert.Equal(once + beklenen, KategoriToplami);
            Assert.Equal(once + beklenen, _araclar.MusaitAraclariListele().Count);
        }

        [Fact]
        public void Ana_sayfa_ve_kategoriler_ayni_sayiyi_verir() => Assert.Equal(KategoriToplami, AnaSayfaSayisi);

        [Fact]
        public void Uygun_arac_musait_sayilir() => SayiDegisimi(1, () => YeniArac());

        [Theory]
        [InlineData(AracDurumu.Bakimda)]
        [InlineData(AracDurumu.Kirada)]
        public void Bakimdaki_ve_kiradaki_arac_musait_sayilmaz(AracDurumu durum) => SayiDegisimi(0, () => YeniArac(durum));

        [Theory]
        [InlineData("sigorta")]
        [InlineData("kasko")]
        [InlineData("muayene")]
        public void Belgesi_gecmis_arac_musait_sayilmaz(string belge)
        {
            DateTime dun = DateTime.Today.AddDays(-1);
            Arac arac = null!;
            SayiDegisimi(0, () => arac = YeniArac(ayarla: a =>
            {
                if (belge == "sigorta") a.TrafikSigortasiBitis = dun;
                if (belge == "kasko") a.KaskoBitis = dun;
                if (belge == "muayene") a.MuayeneBitis = dun;
            }));
            Assert.False(AralikListesinde(arac, 0, 3));   // web'deki asistan ve araç listesi bu metodu kullanır
        }

        [Fact]
        public void Belgesi_kiralama_bitmeden_dolacak_arac_o_tarihlerde_musait_degildir()
        {
            Arac arac = YeniArac(ayarla: a => a.KaskoBitis = DateTime.Today.AddDays(5));
            Assert.True(AralikListesinde(arac, 1, 5));
            Assert.False(AralikListesinde(arac, 1, 6));
        }

        [Fact]
        public void Rezervasyonu_bugun_baslamis_arac_durumu_guncellenmemis_olsa_da_kiradadir() =>
            SayiDegisimi(0, () => Kirala(YeniArac(), -1, 3));

        [Fact]
        public void Ileri_tarihli_rezervasyon_araci_bugun_musait_olmaktan_cikarmaz()
        {
            Arac arac = null!;
            SayiDegisimi(1, () => Kirala(arac = YeniArac(), 10, 12));
            Assert.False(AralikListesinde(arac, 11, 14));
        }

        [Fact]
        public void Iadesi_geciken_arac_bugun_icin_verilemez()
        {
            Arac arac = YeniArac(AracDurumu.Kirada);
            Kirala(arac, -5, -2);

            Assert.False(AralikListesinde(arac, 0, 2));
            var ex = Assert.Throws<IsKuraliException>(() =>
                new KiralamaServisi(_ctx).AracKiralanabilirMi(arac, DateTime.Today, DateTime.Today.AddDays(2)));
            Assert.Contains("başka bir kiralamada", ex.Message);
        }
    }
}
