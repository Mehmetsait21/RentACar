using RentACar.Business;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Rezervasyonlarım ekranındaki görünür durum ve geri sayım kuralları.</summary>
    public class RezervasyonDurumTestleri
    {
        private static readonly DateTime Bugun = new(2026, 12, 18);

        private static Kiralama Yap(int baslangicGun, int bitisGun, KiralamaDurumu durum = KiralamaDurumu.Aktif) => new()
        {
            BaslangicTarihi = Bugun.AddDays(baslangicGun), BitisTarihi = Bugun.AddDays(bitisGun), Durum = durum
        };

        [Theory]
        [InlineData(2, 5, GorunurDurum.TeslimBekliyor)]
        [InlineData(0, 3, GorunurDurum.Kullanimda)]
        [InlineData(-2, 0, GorunurDurum.Kullanimda)]
        [InlineData(-5, -1, GorunurDurum.Gecikmis)]
        public void Aktif_kiralamanin_gorunur_durumu_tarihlerden_hesaplanir(int bas, int bit, GorunurDurum beklenen) =>
            Assert.Equal(beklenen, KiralamaServisi.GorunurDurumuHesapla(Yap(bas, bit), Bugun));

        [Fact]
        public void Tamamlanan_ve_iptal_kendi_durumunu_korur()
        {
            Assert.Equal(GorunurDurum.Tamamlandi, KiralamaServisi.GorunurDurumuHesapla(Yap(-5, -1, KiralamaDurumu.Tamamlandi), Bugun));
            Assert.Equal(GorunurDurum.Iptal, KiralamaServisi.GorunurDurumuHesapla(Yap(2, 5, KiralamaDurumu.Iptal), Bugun));
        }

        [Fact]
        public void Geri_sayim_metinleri()
        {
            Assert.Equal("Teslime 2 gün kaldı", KiralamaServisi.GeriSayimMetni(Yap(2, 5), Bugun));
            Assert.Equal("İadeye 1 gün kaldı", KiralamaServisi.GeriSayimMetni(Yap(-2, 1), Bugun));
            Assert.Equal("3 gün gecikti", KiralamaServisi.GeriSayimMetni(Yap(-8, -3), Bugun));
            Assert.Null(KiralamaServisi.GeriSayimMetni(Yap(-8, -3, KiralamaDurumu.Tamamlandi), Bugun));
        }

        [Fact]
        public void Yalnizca_baslamamis_rezervasyon_iptal_edilebilir()
        {
            Assert.True(KiralamaServisi.IptalEdilebilirMi(Yap(2, 5), Bugun));
            Assert.False(KiralamaServisi.IptalEdilebilirMi(Yap(0, 5), Bugun));
            Assert.False(KiralamaServisi.IptalEdilebilirMi(Yap(2, 5, KiralamaDurumu.Iptal), Bugun));
        }
    }
}
