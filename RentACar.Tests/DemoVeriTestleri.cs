using Microsoft.EntityFrameworkCore;
using RentACar.Business;
using RentACar.DataAccess;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Demo verileri: sayılar istenen dağılımda mı, iş kurallarına uyuyor mu, ikinci kez yükleme reddediliyor mu?</summary>
    [Collection("Veritabanı")]
    public class DemoVeriTestleri : IDisposable
    {
        private readonly GeciciVeritabani _vt = new();   // her test kendi temiz veritabanıyla çalışır
        private readonly RentACarDbContext _ctx = new();
        private static DateTime Bugun => DateTime.Today;

        private List<Kiralama> Yukle()
        {
            Assert.Equal(25, new DemoVeriServisi(_ctx).Yukle());
            using var temiz = new RentACarDbContext();   // kayıtlar gerçekten veritabanından okunsun
            return temiz.Kiralamalar.Include(k => k.Arac.Kategori).Include(k => k.Musteri).Include(k => k.Odemeler)
                .Include(k => k.GuvencePaketi).AsNoTracking().OrderBy(k => k.Id).ToList();
        }

        [Fact]
        public void Dagilim_istenen_gibi()
        {
            var k = Yukle();
            Assert.Equal(25, k.Count);
            Assert.Equal(17, k.Count(x => x.Durum == KiralamaDurumu.Tamamlandi));
            Assert.All(k.Where(x => x.Durum == KiralamaDurumu.Tamamlandi), x => Assert.Equal(0, x.KalanBorc));
            var durumlar = k.ToLookup(x => KiralamaServisi.GorunurDurumuHesapla(x, Bugun));
            Assert.Equal(3, durumlar[GorunurDurum.Kullanimda].Count(x => x.BitisTarihi.Date > Bugun));
            Assert.Single(durumlar[GorunurDurum.Kullanimda], x => x.BitisTarihi.Date == Bugun);
            Assert.Single(durumlar[GorunurDurum.Gecikmis]);
            Assert.Equal(2, durumlar[GorunurDurum.TeslimBekliyor].Count());
            Assert.Single(durumlar[GorunurDurum.Iptal]);
            Assert.All(k, x => Assert.True(x.BaslangicTarihi >= Bugun.AddDays(-60)));
        }

        [Fact]
        public void Is_kurallarina_uyar()
        {
            var k = Yukle();
            Assert.Equal(25, k.Select(x => x.RezervasyonNo).Distinct().Count());
            foreach (var x in k)
            {
                Assert.Matches(@"^TRC-\d{4}-\d{6}$", x.RezervasyonNo);
                KiralamaKurallari.SurucuKontrol(x.Musteri, x.Arac.Kategori.Ad, x.BaslangicTarihi);
                KiralamaKurallari.PoliceKontrol(x.Arac, x.BaslangicTarihi, x.BitisTarihi);
                Assert.NotEqual(AracDurumu.Bakimda, x.Arac.Durum);
                Assert.True(x.OdenenTutar <= x.ToplamUcret);
                Assert.All(x.Odemeler, o => Assert.True(o.OdemeTarihi.Date <= Bugun));
            }

            // Aynı araç aynı günde iki kiralamada olamaz
            var gecerli = k.Where(x => x.Durum != KiralamaDurumu.Iptal).ToList();
            foreach (var a in gecerli)
                Assert.DoesNotContain(gecerli, b => b.Id != a.Id && b.AracId == a.AracId &&
                    a.BaslangicTarihi <= (b.TeslimTarihi ?? b.BitisTarihi) && b.BaslangicTarihi <= (a.TeslimTarihi ?? a.BitisTarihi));

            // Kirada görünen araçlar = başlamış ve teslim alınmamış kiralamaların araçları
            var disarida = k.Where(x => x.Durum == KiralamaDurumu.Aktif && x.BaslangicTarihi.Date <= Bugun).Select(x => x.AracId).Order();
            Assert.Equal(disarida, _ctx.Araclar.Where(a => a.Durum == AracDurumu.Kirada).Select(a => a.Id).ToList().Order());
        }

        [Fact]
        public void Ikinci_kez_yuklenmez()
        {
            Yukle();
            using var yeni = new RentACarDbContext();
            var servis = new DemoVeriServisi(yeni);
            Assert.True(servis.YukluMu());
            Assert.Throws<IsKuraliException>(() => servis.Yukle());
            Assert.Equal(25, yeni.Kiralamalar.Count());
        }

        [Fact]
        public void Uygun_arac_yoksa_hicbir_sey_kaydedilmez()
        {
            foreach (var a in _ctx.Araclar.Include(a => a.Kategori).Where(a => a.Kategori.Ad == "Lüks")) a.Durum = AracDurumu.Bakimda;
            _ctx.SaveChanges();
            int musteri = _ctx.Musteriler.Count();
            Assert.Throws<IsKuraliException>(() => new DemoVeriServisi(_ctx).Yukle());
            _ctx.SaveChanges();   // bağlamda yarım kayıt kalsaydı burada yazılırdı
            Assert.Equal(0, _ctx.Kiralamalar.Count());
            Assert.Equal(musteri, _ctx.Musteriler.Count());
            Assert.DoesNotContain(_ctx.Araclar.ToList(), a => a.Durum == AracDurumu.Kirada);
        }

        [Fact]
        public void Yalnizca_yonetici_yukleyebilir()
        {
            Assert.True(new YoneticiOturumu("yonetici").Yapabilir(Islem.DemoVeriYukle));
            Assert.False(new MusteriOturumu("Ahmet Yılmaz", 1).Yapabilir(Islem.DemoVeriYukle));
            Assert.False(new MisafirOturumu().Yapabilir(Islem.DemoVeriYukle));
        }

        public void Dispose() { _ctx.Dispose(); _vt.Dispose(); }
    }
}
