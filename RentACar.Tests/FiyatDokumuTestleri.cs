using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Decorator zinciriyle üretilen fiyat dökümünün doğruluğu (örnek araçlar gerçek filodaki gibidir).</summary>
    public class FiyatDokumuTestleri
    {
        private static Arac Tucson() => new() { Plaka = "06 MNO 505", Marka = "Hyundai", Model = "Tucson", Yil = 2024, GunlukUcret = 2600, Kategori = new Kategori { Ad = "SUV" } };
        private static Arac Bmw() => new() { Plaka = "35 TUV 707", Marka = "BMW", Model = "520i", Yil = 2024, GunlukUcret = 4500, Kategori = new Kategori { Ad = "Lüks" } };

        private static GuvencePaketi Temel() => new() { Ad = "Temel Güvence", GunlukUcret = 0, MuafiyetTutari = 20000 };
        private static GuvencePaketi Tam() => new() { Ad = "Tam Güvence", GunlukUcret = 550, MuafiyetTutari = 0 };

        [Fact]
        public void Eski_hesap_degismedi_Tucson_3_gun_8580()
        {
            decimal toplam = new Business.FiyatHesaplama.SuvFiyatHesaplayici().Hesapla(2600, 3);
            Assert.Equal(8580m, toplam);
        }

        [Fact]
        public void Temel_guvence_ile_Tucson_3_gun_8580()
        {
            var d = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi { Arac = Tucson(), GunSayisi = 3, Guvence = Temel() });
            Assert.Equal(8580m, d.Toplam);
        }

        [Fact]
        public void Temel_guvence_ile_BMW_10_gun_48600()
        {
            var d = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi { Arac = Bmw(), GunSayisi = 10, Guvence = Temel() });
            Assert.Equal(48600m, d.Toplam);
            Assert.Equal(4500m, d.AracKirasi / 10);
            Assert.Equal(5400m, d.UzunDonemIndirimi);   // kategori farkından sonraki tutarın %10'u
        }

        [Fact]
        public void Tucson_3_gun_Tam_guvence_10230()
        {
            var d = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi { Arac = Tucson(), GunSayisi = 3, Guvence = Tam() });
            Assert.Equal(10230m, d.Toplam);
            Assert.Equal(1650m, d.Guvence);
        }

        [Fact]
        public void BMW_10_gun_Tam_guvence_59600_luks_guvence_2_kati()
        {
            var d = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi { Arac = Bmw(), GunSayisi = 10, Guvence = Tam() });
            Assert.Equal(59600m, d.Toplam);
            Assert.Equal(11000m, d.Guvence);   // 550 x 2 (Lüks) x 10 gün
        }

        [Fact]
        public void Luks_kategoride_muafiyet_2_katidir()
        {
            Assert.Equal(40000m, Temel().MuafiyetHesapla("Lüks"));
            Assert.Equal(20000m, Temel().MuafiyetHesapla("SUV"));
        }

        [Fact]
        public void Kampanya_indirimi_yalnizca_arac_kirasina_uygulanir()
        {
            var talep = new FiyatTalebi
            {
                Arac = Tucson(), GunSayisi = 3, Guvence = Tam(),
                Kampanya = new KampanyaSonucu("KURUMSAL12", "Kurumsal", 0.12m, false)
            };
            var d = FiyatDokumuFabrikasi.Hesapla(talep);
            Assert.Equal(1029.60m, d.KampanyaIndirimi);      // 8580 x %12
            Assert.Equal(1650m, d.Guvence);                  // güvence indirimden etkilenmez
            Assert.Equal(8580m - 1029.60m + 1650m, d.Toplam);
        }

        [Fact]
        public void Ek_hizmetler_gunluk_ucretle_eklenir()
        {
            var talep = new FiyatTalebi
            {
                Arac = Tucson(), GunSayisi = 3,
                EkHizmetler = new[] { new EkHizmet { Ad = "Navigasyon", GunlukUcret = 75 }, new EkHizmet { Ad = "Ek Sürücü", GunlukUcret = 150 } }
            };
            var d = FiyatDokumuFabrikasi.Hesapla(talep);
            Assert.Equal(675m, d.EkHizmetToplami);           // (75 + 150) x 3
            Assert.Equal(8580m + 675m, d.Toplam);
        }

        [Fact]
        public void Luks_kampanyasinda_navigasyon_ucretsiz_olur()
        {
            var talep = new FiyatTalebi
            {
                Arac = Bmw(), GunSayisi = 3,
                EkHizmetler = new[] { new EkHizmet { Ad = "Navigasyon", GunlukUcret = 75 }, new EkHizmet { Ad = "Kar Zinciri", GunlukUcret = 50 } },
                Kampanya = new KampanyaSonucu("LUKS3GUN", "Lüks", 0m, true)
            };
            var d = FiyatDokumuFabrikasi.Hesapla(talep);
            Assert.Equal(150m, d.EkHizmetToplami);           // sadece kar zinciri (50 x 3) ücretli
        }
    }
}
