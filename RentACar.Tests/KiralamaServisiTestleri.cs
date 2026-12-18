using RentACar.Business;
using RentACar.DataAccess;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Veritabanı fixture'ı: geçici bir .db dosyası oluşturur, örnek veriyi yükler.</summary>
    public class GeciciVeritabani : IDisposable
    {
        public string Klasor { get; } = Path.Combine(Path.GetTempPath(), "rentacar-test-" + Guid.NewGuid());

        public GeciciVeritabani()
        {
            Directory.CreateDirectory(Klasor);
            RentACarDbContext.VeritabaniYolu = Path.Combine(Klasor, "test.db");
            VeritabaniBaslatici.Baslat();
        }

        public void Dispose()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(Klasor, true); } catch (IOException) { /* temizlik başarısızsa test sonucu etkilenmez */ }
        }
    }

    /// <summary>Tarih çakışması, poliçe, rezervasyon numarası ve ek hizmet kaydı (gerçek SQLite ile).</summary>
    public class KiralamaServisiTestleri : IClassFixture<GeciciVeritabani>
    {
        private readonly KiralamaServisi _servis;
        private readonly AracServisi _araclar;
        private readonly int _musteriId;   // Ahmet Yılmaz (1988 doğumlu, 2015 ehliyet)

        public KiralamaServisiTestleri(GeciciVeritabani _)
        {
            var ctx = new RentACarDbContext();
            _servis = new KiralamaServisi(ctx);
            _araclar = new AracServisi(ctx);
            _musteriId = ctx.Musteriler.First(m => m.Ad == "Ahmet").Id;
        }

        private Arac Arac(string plaka) => _araclar.Listele().First(a => a.Plaka == plaka);

        [Fact]
        public void Tarih_cakismasi_Durum_alanina_degil_tarih_araligina_bakar()
        {
            var civic = Arac("34 EFG 515");
            DateTime bas = DateTime.Today.AddDays(20), bit = DateTime.Today.AddDays(23);

            var ilk = _servis.KiralamaBaslat(new KiralamaIstegi { MusteriId = _musteriId, AracId = civic.Id, Baslangic = bas, Bitis = bit });
            Assert.Equal(AracDurumu.Musait, Arac("34 EFG 515").Durum);   // gelecekteki kiralama aracı "Kirada" yapmaz

            // Çakışan tarihler reddedilir
            Assert.Throws<IsKuraliException>(() => _servis.KiralamaBaslat(
                new KiralamaIstegi { MusteriId = _musteriId, AracId = civic.Id, Baslangic = bas.AddDays(2), Bitis = bit.AddDays(2) }));

            // Çakışmayan tarihler kabul edilir (araç Musait olduğu için)
            var ikinci = _servis.KiralamaBaslat(new KiralamaIstegi { MusteriId = _musteriId, AracId = civic.Id, Baslangic = bit.AddDays(1), Bitis = bit.AddDays(3) });
            Assert.NotEqual(ilk.Id, ikinci.Id);
        }

        [Fact]
        public void Rezervasyon_no_biciminde_ve_benzersiz()
        {
            var a = Arac("06 HJK 616");
            var k1 = _servis.KiralamaBaslat(new KiralamaIstegi { MusteriId = _musteriId, AracId = a.Id, Baslangic = DateTime.Today.AddDays(40), Bitis = DateTime.Today.AddDays(41) });
            var k2 = _servis.KiralamaBaslat(new KiralamaIstegi { MusteriId = _musteriId, AracId = a.Id, Baslangic = DateTime.Today.AddDays(45), Bitis = DateTime.Today.AddDays(46) });
            Assert.Matches($@"^TRC-{DateTime.Today.Year}-\d{{6}}$", k1.RezervasyonNo);
            Assert.NotEqual(k1.RezervasyonNo, k2.RezervasyonNo);
        }

        [Fact]
        public void Trafik_sigortasi_gecmis_arac_kiralanamaz()
        {
            var corsa = Arac("35 BCD 414");   // tohum veride trafik sigortası 9 gün önce bitmiş
            var ex = Assert.Throws<IsKuraliException>(() => _servis.KiralamaBaslat(
                new KiralamaIstegi { MusteriId = _musteriId, AracId = corsa.Id, Baslangic = DateTime.Today.AddDays(5), Bitis = DateTime.Today.AddDays(7) }));
            Assert.Contains("Trafik sigortası", ex.Message);
            Assert.DoesNotContain(_araclar.KiralanabilirAraclariListele(DateTime.Today.AddDays(5), DateTime.Today.AddDays(7)), x => x.Plaka == "35 BCD 414");
        }

        [Fact]
        public void Tam_kiralama_guvence_ek_hizmet_ve_indirimi_kaydeder()
        {
            var guvence = new GuvenceServisi(new RentACarDbContext());
            var tam = guvence.PaketleriListele().Single(p => p.Ad == "Tam Güvence");
            var ekler = guvence.EkHizmetleriListele().Where(h => h.Ad is "Ek Sürücü" or "Navigasyon").Select(h => h.Id).ToList();

            var arac = Arac("07 ABC 919");   // Peugeot 3008, SUV 2700/gün
            DateTime bas = DateTime.Today.AddDays(60);   // alış >= 14 gün sonra: ERKEN10 geçerli
            var k = _servis.KiralamaBaslat(new KiralamaIstegi
            {
                MusteriId = _musteriId, AracId = arac.Id, Baslangic = bas, Bitis = bas.AddDays(3),
                GuvencePaketiId = tam.Id, EkHizmetIdleri = ekler, KampanyaKodu = "erken10", AlisSubesi = "istanbul-kadikoy"
            });

            // 3 gün: 8100 kira * 1.10 = 8910 → %10 kampanya 891 → 8019; güvence 550*3 = 1650; ek hizmetler (150+75)*3 = 675
            Assert.Equal(8019m + 1650m + 675m, k.ToplamUcret);
            Assert.Equal(891m, k.IndirimTutari);
            Assert.Equal("ERKEN10", k.KampanyaKodu);
            Assert.Equal(2, k.EkHizmetler.Count);
            Assert.Equal("istanbul-kadikoy", k.IadeSubesi);   // iade şubesi verilmezse alış şubesi
        }
    }
}
