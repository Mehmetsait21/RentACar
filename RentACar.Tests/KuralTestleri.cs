using RentACar.Business;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Sürücü, poliçe ve kampanya kodu kuralları (veritabanı gerektirmez).</summary>
    public class KuralTestleri
    {
        private static readonly DateTime Bugun = new(2026, 12, 18);   // Cuma

        private static Musteri Surucu(int yas, int ehliyetYili) => new()
        {
            Ad = "Test", Soyad = "Sürücü", TCKimlikNo = "10000000146", Telefon = "05321234567",
            EhliyetNo = "X1", DogumTarihi = Bugun.AddYears(-yas).AddDays(-1), EhliyetTarihi = Bugun.AddYears(-ehliyetYili).AddDays(-1)
        };

        private static Arac AracYap(string kategori) => new()
        {
            Plaka = "34 TST 001", Marka = "Test", Model = "Araç", Yil = 2024, GunlukUcret = 1000, Kategori = new Kategori { Ad = kategori }
        };

        // ---- Sürücü
        [Theory]
        [InlineData(20, 5, false)]
        [InlineData(21, 1, true)]
        [InlineData(30, 0, false)]
        public void Normal_kategori_21_yas_ve_1_yil_ehliyet(int yas, int ehliyet, bool gecerli)
        {
            if (gecerli) KiralamaKurallari.SurucuKontrol(Surucu(yas, ehliyet), "SUV", Bugun);
            else Assert.Throws<IsKuraliException>(() => KiralamaKurallari.SurucuKontrol(Surucu(yas, ehliyet), "SUV", Bugun));
        }

        [Theory]
        [InlineData(24, 5, false)]
        [InlineData(25, 2, false)]
        [InlineData(25, 3, true)]
        public void Luks_kategori_25_yas_ve_3_yil_ehliyet(int yas, int ehliyet, bool gecerli)
        {
            if (gecerli) KiralamaKurallari.SurucuKontrol(Surucu(yas, ehliyet), "Lüks", Bugun);
            else Assert.Throws<IsKuraliException>(() => KiralamaKurallari.SurucuKontrol(Surucu(yas, ehliyet), "Lüks", Bugun));
        }

        [Fact]
        public void Dogum_tarihi_yoksa_tamamlanmasi_istenir()
        {
            var m = Surucu(30, 5);
            m.DogumTarihi = null;
            var ex = Assert.Throws<IsKuraliException>(() => KiralamaKurallari.SurucuKontrol(m, "SUV", Bugun));
            Assert.Contains("doğum tarihi", ex.Message);
        }

        // ---- Poliçe
        [Fact]
        public void Suresi_gecmis_police_kiralamayi_engeller()
        {
            var a = AracYap("SUV");
            a.TrafikSigortasiBitis = Bugun.AddDays(-1);
            Assert.Throws<IsKuraliException>(() => KiralamaKurallari.PoliceKontrol(a, Bugun, Bugun.AddDays(3)));
        }

        [Fact]
        public void Kiralama_sirasinda_dolacak_kasko_engeller_ama_sonra_dolacak_engellemez()
        {
            var a = AracYap("SUV");
            a.KaskoBitis = Bugun.AddDays(5);
            Assert.Throws<IsKuraliException>(() => KiralamaKurallari.PoliceKontrol(a, Bugun, Bugun.AddDays(10)));
            KiralamaKurallari.PoliceKontrol(a, Bugun, Bugun.AddDays(5));   // bitiş günü hâlâ geçerli
        }

        [Fact]
        public void Police_durumu_gecerli_yaklasiyor_doldu()
        {
            var a = AracYap("SUV");
            a.TrafikSigortasiBitis = Bugun.AddDays(200); a.KaskoBitis = Bugun.AddDays(200); a.MuayeneBitis = Bugun.AddDays(200);
            Assert.Equal(PoliceDurumu.Gecerli, a.PoliceDurumuHesapla(Bugun));
            a.KaskoBitis = Bugun.AddDays(20);
            Assert.Equal(PoliceDurumu.Yaklasiyor, a.PoliceDurumuHesapla(Bugun));
            a.KaskoBitis = Bugun.AddDays(-1);
            Assert.Equal(PoliceDurumu.SuresiDoldu, a.PoliceDurumuHesapla(Bugun));
        }

        // ---- Kampanya kodu
        [Fact]
        public void HAFTAICI10_yalnizca_pazartesi_persembe()
        {
            var a = AracYap("Ekonomik");
            var pazartesi = new DateTime(2026, 12, 21);
            var cuma = new DateTime(2026, 12, 25);
            Assert.Equal(0.10m, KampanyaKoduDogrulayici.Dogrula("haftaici10", a, pazartesi, pazartesi.AddDays(3), Bugun).IndirimOrani);
            var ex = Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("HAFTAICI10", a, cuma, cuma.AddDays(3), Bugun));
            Assert.Contains("Pazartesi", ex.Message);
        }

        [Fact]
        public void ERKEN10_en_az_14_gun_sonra()
        {
            var a = AracYap("Ekonomik");
            Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("ERKEN10", a, Bugun.AddDays(13), Bugun.AddDays(16), Bugun));
            Assert.Equal(0.10m, KampanyaKoduDogrulayici.Dogrula("ERKEN10", a, Bugun.AddDays(14), Bugun.AddDays(17), Bugun).IndirimOrani);
        }

        [Fact]
        public void LUKS3GUN_luks_ve_3_gun_navigasyonu_ucretsiz_yapar()
        {
            var luks = AracYap("Lüks");
            Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("LUKS3GUN", AracYap("SUV"), Bugun, Bugun.AddDays(3), Bugun));
            Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("LUKS3GUN", luks, Bugun, Bugun.AddDays(2), Bugun));
            var sonuc = KampanyaKoduDogrulayici.Dogrula("LUKS3GUN", luks, Bugun, Bugun.AddDays(3), Bugun);
            Assert.True(sonuc.NavigasyonUcretsiz);
            Assert.Equal(0m, sonuc.IndirimOrani);
        }

        [Fact]
        public void Kurumsal_kodlar_her_zaman_gecerli_ve_gecersiz_kod_reddedilir()
        {
            var a = AracYap("Ekonomik");
            Assert.Equal(0.12m, KampanyaKoduDogrulayici.Dogrula("KURUMSAL12", a, Bugun, Bugun.AddDays(1), Bugun).IndirimOrani);
            Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("YOKBOYLEKOD", a, Bugun, Bugun.AddDays(1), Bugun));
            Assert.Throws<IsKuraliException>(() => KampanyaKoduDogrulayici.Dogrula("", a, Bugun, Bugun.AddDays(1), Bugun));
        }
    }
}
