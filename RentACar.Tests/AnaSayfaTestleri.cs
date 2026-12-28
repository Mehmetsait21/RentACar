using RentACar.Business;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Ana Sayfa'daki "Bu Ay Gelir" ve "Son 30 Gün Gelir" hesapları (veritabanı gerekmez).</summary>
    public class AnaSayfaTestleri
    {
        private static readonly DateTime Bugun = new(2026, 3, 10);
        private static Odeme Odeme(int yil, int ay, int gun, decimal tutar) => new() { OdemeTarihi = new DateTime(yil, ay, gun, 15, 30, 0), Tutar = tutar };

        private static readonly Odeme[] Odemeler =
        {
            Odeme(2026, 3, 10, 100), Odeme(2026, 3, 10, 50), Odeme(2026, 3, 1, 200),
            Odeme(2026, 2, 9, 400),    // 30 günlük aralığın ilk günü
            Odeme(2026, 2, 8, 800),    // aralığın bir gün dışında
            Odeme(2025, 3, 10, 1600)   // geçen yılın aynı ayı
        };

        [Fact]
        public void Bu_ay_gelir_yalnizca_bu_yilin_bu_ayi() =>
            Assert.Equal(350, AnaSayfaServisi.BuAyGeliriHesapla(Odemeler, Bugun));

        [Fact]
        public void Son_30_gun_bos_gunleri_de_icerir()
        {
            var gunler = AnaSayfaServisi.GunlukGelirleriHesapla(Odemeler, Bugun);
            Assert.Equal(30, gunler.Count);
            Assert.Equal(new GunlukGelir(new DateTime(2026, 2, 9), 400), gunler[0]);
            Assert.Equal(new GunlukGelir(Bugun, 150), gunler[^1]);
            Assert.Equal(750, gunler.Sum(g => g.Tutar));
        }
    }
}
