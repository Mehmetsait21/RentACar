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
    [Collection("Veritabanı")]   // veritabanı yolu ortaktır: bu gruptaki sınıflar paralel değil sırayla çalışır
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
            Assert.DoesNotContain(_araclar.MusaitAraclariListele(DateTime.Today.AddDays(5), DateTime.Today.AddDays(7)), x => x.Plaka == "35 BCD 414");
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

        [Fact]
        public void Dokum_kampanya_ve_gecikmeyi_ayri_kalem_gosterir_toplam_tutar()
        {
            using var ctx = new RentACarDbContext();
            var arac = ctx.Araclar.First(a => a.Plaka == "06 HJK 616");   // Orta Sınıf, 2.100 ₺
            var k = new Kiralama
            {
                AracId = arac.Id, MusteriId = _musteriId, BaslangicTarihi = DateTime.Today.AddDays(-10), BitisTarihi = DateTime.Today.AddDays(-7),
                KampanyaKodu = "HAFTAICI10", IndirimTutari = 630, ToplamUcret = 5670
            };
            ctx.Kiralamalar.Add(k);
            ctx.SaveChanges();

            var servis = new KiralamaServisi(ctx);
            Assert.Equal(1, KiralamaYonetimOzeti.Hesapla(new[] { k }, DateTime.Today).Geciken);
            decimal gecikme = servis.TeslimAl(k.Id, DateTime.Today.AddDays(-5), arac.Kilometre + 100);
            Assert.Equal(2 * 2100 * 1.5m, gecikme);

            var dokum = servis.KiralamaDokumuGetir(k.Id);
            Assert.Equal(630, dokum.KampanyaIndirimi);
            Assert.Equal(gecikme, dokum.TurToplami(RentACar.Business.FiyatHesaplama.KalemTuru.GecikmeUcreti));
            Assert.Equal(k.ToplamUcret, dokum.Toplam);
        }

        [Fact]
        public void Yonetim_ozeti_gorunur_duruma_gore_sayar()
        {
            DateTime bugun = new(2026, 12, 22);
            Kiralama K(int bas, int bit, KiralamaDurumu d = KiralamaDurumu.Aktif) =>
                new() { BaslangicTarihi = bugun.AddDays(bas), BitisTarihi = bugun.AddDays(bit), ToplamUcret = 1000, Durum = d };

            var ozet = KiralamaYonetimOzeti.Hesapla(new[] { K(2, 4), K(-2, 0), K(-5, -1), K(-9, -7, KiralamaDurumu.Tamamlandi), K(1, 2, KiralamaDurumu.Iptal) }, bugun);
            Assert.Equal(new KiralamaYonetimOzeti(Aktif: 3, BugunDonecek: 1, Geciken: 1, TahsilEdilecek: 4000), ozet);
        }

        [Fact]
        public void Silme_engeli_kiralama_ve_hesap_varsa_nedenini_soyler()
        {
            using var ctx = new RentACarDbContext();
            var servis = new MusteriServisi(ctx);
            Musteri Yeni(string tc) => new() { Ad = "Sil", Soyad = "Deneme", TCKimlikNo = tc, Telefon = "05051234567", EhliyetNo = "E1", EhliyetTarihi = new DateTime(2015, 1, 1) };
            var bos = Yeni("41111111111"); servis.Ekle(bos);
            var dolu = Yeni("42222222222"); servis.Ekle(dolu);
            ctx.Kiralamalar.Add(new Kiralama { AracId = ctx.Araclar.First().Id, MusteriId = dolu.Id, BaslangicTarihi = DateTime.Today.AddDays(-9), BitisTarihi = DateTime.Today.AddDays(-8), Durum = KiralamaDurumu.Tamamlandi });
            ctx.SaveChanges();

            Assert.Null(servis.SilmeEngeli(bos.Id));
            Assert.Contains("kiralama geçmişi", servis.SilmeEngeli(dolu.Id));
            Assert.Throws<IsKuraliException>(() => servis.Sil(dolu.Id));
            servis.Sil(bos.Id);
            Assert.Null(servis.Getir(bos.Id));
        }

        [Theory]
        [InlineData("Ekonomik", "%10 indirimli", "21 yaş, 1 yıl ehliyet")]
        [InlineData("Orta Sınıf", "standart fiyat", "21 yaş, 1 yıl ehliyet")]
        [InlineData("SUV", "%10 ek ücretli", "21 yaş, 1 yıl ehliyet")]
        [InlineData("Lüks", "%20 ek ücretli", "25 yaş, 3 yıl ehliyet")]
        public void Kategori_kartindaki_kurallar_koddan_okunur(string ad, string fiyat, string surucu)
        {
            var ozet = new KategoriOzeti(new Kategori { Ad = ad }, new MusaitlikHesabi(Array.Empty<Kiralama>(), DateTime.Today));
            Assert.Equal(fiyat, ozet.FiyatKurali);
            Assert.Equal(surucu, ozet.SurucuSarti);
            Assert.Null(ozet.SilmeEngeli);   // araç yoksa silinebilir
        }

        [Fact]
        public void Kategori_ozeti_sirali_gelir_ve_aracli_kategori_silinemez()
        {
            using var ctx = new RentACarDbContext();
            var servis = new KategoriServisi(ctx);
            var liste = servis.OzetListele();
            Assert.Equal(new[] { "Ekonomik", "Orta Sınıf", "SUV", "Lüks" }, liste.Select(k => k.Kategori.Ad).Take(4));
            Assert.All(liste.Take(4), k => { Assert.NotNull(k.SilmeEngeli); Assert.InRange(k.MusaitSayisi, 0, k.AracSayisi); });
            var ex = Assert.Throws<IsKuraliException>(() => servis.Sil(liste[0].Kategori.Id));
            Assert.Equal(liste[0].SilmeEngeli, ex.Message);
        }
    }
}
