using RentACar.Business;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Müşteri özeti (sayı, harcama, borç) ve telefon/TC biçimi.</summary>
    public class MusteriTestleri
    {
        [Theory]
        [InlineData("5051234567")]
        [InlineData("05051234567")]
        [InlineData("+90 505 123 45 67")]
        [InlineData("0505-123-4567")]
        public void Telefon_tek_bicime_cevrilir(string girilen) =>
            Assert.Equal("0505 123 45 67", MetinBicimi.Telefon(girilen));

        [Fact]
        public void Tc_maskelenir()
        {
            Assert.Equal("113******92", MetinBicimi.TcMaskele("11312345692"));
            Assert.DoesNotContain("1", MetinBicimi.TcMaskele("111"));   // hatalı uzunlukta hiçbir hane görünmez
        }

        [Fact]
        public void Ozet_iptal_edilenleri_saymaz_ve_borcu_hesaplar()
        {
            var m = new Musteri { Ad = "Ali", Soyad = "Veli" };
            var ozet = new MusteriOzeti(m, new[]
            {
                new Kiralama { ToplamUcret = 1000, Durum = KiralamaDurumu.Tamamlandi, Odemeler = { new Odeme { Tutar = 1000 } } },
                new Kiralama { ToplamUcret = 3000, Durum = KiralamaDurumu.Aktif, Odemeler = { new Odeme { Tutar = 500 } } },
                new Kiralama { ToplamUcret = 9000, Durum = KiralamaDurumu.Iptal }
            });

            Assert.Equal(2, ozet.KiralamaSayisi);
            Assert.Equal(4000, ozet.ToplamHarcama);
            Assert.Equal(2500, ozet.KalanBorc);
            Assert.True(ozet.AktifKiralamaVar);
            Assert.True(ozet.KayitVar);
            Assert.True(ozet.BuAyYeni(DateTime.Today));
        }
    }
}
