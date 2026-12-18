using System.Globalization;
using System.Text.RegularExpressions;
using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>
    /// İnternet ve API anahtarı gerektirmeyen yedek motor. İsteğin içinden kişi sayısı, bagaj, bütçe,
    /// vites ve yakıt tercihini bulur, her araca puan verir ve en yüksek puanlıları önerir.
    /// </summary>
    public sealed class KuralTabanliOneriServisi : IAracOneriServisi
    {
        private const int EnFazlaOneri = 3;
        private const int ValizLitre = 100;   // bir valizin kapladığı yaklaşık hacim

        private static readonly CultureInfo Turkce = new("tr-TR");

        private static readonly string[] SabitDevamOnerileri = { "Daha ekonomik", "Daha geniş bagaj", "Otomatik olsun", "SUV olsun" };

        public Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> musaitAraclar,
            CancellationToken iptal = default)
        {
            // Çok turlu sohbet: önceki kullanıcı yazıları da hesaba katılır ("Daha ekonomik" öncekine eklenir)
            Tercihler tercih = TercihleriBul(istek.KullaniciMetinleri);
            // Yolculuktan güvence önerisi: kar/dağ → Tam Güvence, uzun yol → Standart
            string guvence = YolculukAnalizi.Analiz(istek.KullaniciMetinleri).Guvence ?? YolculukAnalizi.StandartGuvence;

            var puanli = musaitAraclar
                // Koltuk sayısı yetmeyen araç hiç önerilmez
                .Where(a => KategoriDonanimi.Getir(a.Kategori.Ad).Koltuk >= (tercih.Kisi ?? 1))
                .Select(a => Puanla(a, tercih, istek))
                .OrderByDescending(x => x.Puan)
                .ThenBy(x => x.Oneri.ToplamUcret)
                .Take(EnFazlaOneri)
                .ToList();

            // Ham puan 0-100 uyum yüzdesine çevrilir: taban 60, her puan yarım yüzde, 40-98 arasında sınırlanır
            var oneriler = puanli
                .Select(x => x.Oneri with { UyumPuani = Math.Clamp(60 + x.Puan / 2, 40, 98), OnerilenGuvence = guvence })
                .ToList();

            string aciklama = oneriler.Count == 0
                ? "Bu isteğe uygun müsait araç bulamadım. İsteğinizi biraz esnetmeyi deneyebilirsiniz."
                : $"{istek.GunSayisi} günlük kiralama için isteğinize en uygun {oneriler.Count} aracı seçtim.";

            return Task.FromResult(new OneriSonucu(oneriler, OneriMotoru.KuralTabanli)
            {
                Aciklama = aciklama,
                DevamOnerileri = SabitDevamOnerileri
            });
        }

        // ---------------- Puanlama ----------------

        private static (int Puan, AracOnerisi Oneri) Puanla(Arac arac, Tercihler tercih, OneriIstegi istek)
        {
            var donanim = KategoriDonanimi.Getir(arac.Kategori.Ad);
            decimal toplam = AracOnerisi.FiyatHesapla(arac, istek);
            var uyan = new List<string>();
            var uymayan = new List<string>();
            int puan = 0;

            if (tercih.Kisi is int kisi)
                uyan.Add($"{kisi} kişi için {donanim.Koltuk} koltuk yeterli");

            if (tercih.BagajLitre is int litre)
            {
                if (donanim.Bagaj >= litre) { puan += 20 + donanim.Bagaj / 50; uyan.Add($"{donanim.Bagaj} L bagaj"); }
                else { puan -= 20; uymayan.Add($"bagaj {donanim.Bagaj} L ile dar kalabilir"); }
            }

            if (tercih.Butce is decimal butce)
            {
                // Günlük bütçe araç ücretiyle, toplam bütçe hesaplanan tutarla karşılaştırılır
                decimal tutar = tercih.ButceGunluk ? toplam / istek.GunSayisi : toplam;
                if (tutar <= butce) { puan += 40; uyan.Add("bütçenize uygun"); }
                else
                {
                    // Bütçeyi ne kadar aşarsa o kadar geriye düşer
                    puan -= 40 + (int)Math.Min(60, (tutar - butce) * 100 / butce);
                    uymayan.Add($"bütçenizi {(tutar - butce).ToString("N0", Turkce)} ₺ aşıyor");
                }
            }

            if (tercih.Vites is VitesTipi vites)
            {
                if (arac.VitesTipi == vites) { puan += 30; uyan.Add($"{vites.ToString().ToLower(Turkce)} vites"); }
                else { puan -= 30; uymayan.Add($"vitesi {arac.VitesTipi.ToString().ToLower(Turkce)}"); }
            }

            if (tercih.Yakit is YakitTipi yakit)
            {
                if (arac.YakitTipi == yakit) { puan += 25; uyan.Add($"{YakitAdi(yakit)} yakıtlı"); }
                else { puan -= 15; uymayan.Add($"yakıtı {YakitAdi(arac.YakitTipi)}"); }
            }

            // "Dizel olmasın" denen yakıt geriye düşer
            if (tercih.IstenmeyenYakitlar.Contains(arac.YakitTipi))
            {
                puan -= 40;
                uymayan.Add($"istemediğiniz {YakitAdi(arac.YakitTipi)} yakıtlı");
            }

            if (tercih.Kategori != null && Sadelestir(arac.Kategori.Ad) == tercih.Kategori)
            {
                puan += 30;
                uyan.Add($"{arac.Kategori.Ad} sınıfı");
            }

            // "Ucuz olsun" dendiyse günlük ücret düştükçe puan artar
            if (tercih.Ucuz)
            {
                puan += Math.Max(0, 40 - (int)(arac.GunlukUcret / 100));
                uyan.Add($"günlük {arac.GunlukUcret.ToString("N0", Turkce)} ₺");
            }

            // Madde madde gerekçe: uyan özellikler (en fazla 3, ilk harf büyük) + varsa "Dikkat" maddesi
            var maddeler = uyan.Take(3).Select(BuyukHarf).ToList();
            if (maddeler.Count == 0) maddeler.Add("Müsait ve fiyatı uygun bir seçenek");
            if (uymayan.Count > 0) maddeler.Add("Dikkat: " + string.Join(", ", uymayan));
            return (puan, new AracOnerisi(arac, Gerekce(uyan, uymayan), toplam) { Gerekceler = maddeler });
        }

        private static string BuyukHarf(string s) => char.ToUpper(s[0], Turkce) + s[1..];

        private static string Gerekce(List<string> uyan, List<string> uymayan)
        {
            string metin = uyan.Count > 0 ? string.Join(", ", uyan) + "." : "Müsait ve fiyatı uygun bir seçenek.";
            if (uymayan.Count > 0)
                metin += " Dikkat: " + string.Join(", ", uymayan) + ".";
            return char.ToUpper(metin[0], Turkce) + metin[1..];
        }

        private static string YakitAdi(YakitTipi yakit) =>
            yakit == YakitTipi.LPG ? "LPG" : yakit.ToString().ToLower(Turkce);

        // ---------------- İsteği anlama ----------------

        private sealed record Tercihler(int? Kisi, int? BagajLitre, decimal? Butce, bool ButceGunluk,
            VitesTipi? Vites, YakitTipi? Yakit, string? Kategori, bool Ucuz,
            List<YakitTipi> IstenmeyenYakitlar);

        // Aramalar kolay olsun diye küçük harfe çevrilip Türkçe karakterler sadeleştirilir
        private static string Sadelestir(string metin) => metin.ToLower(Turkce)
            .Replace('ı', 'i').Replace('ş', 's').Replace('ç', 'c')
            .Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('â', 'a');

        private static readonly Dictionary<string, int> SayiAdlari = new()
        {
            ["bir"] = 1, ["iki"] = 2, ["uc"] = 3, ["dort"] = 4, ["bes"] = 5,
            ["alti"] = 6, ["yedi"] = 7, ["sekiz"] = 8, ["dokuz"] = 9
        };

        // "4 kişi", "dört valiz" gibi ifadelerde verilen sözcükten önceki sayıyı bulur
        private static int? Adet(string metin, string sozcuk)
        {
            var m = Regex.Match(metin, $@"\b(\d{{1,2}}|{string.Join('|', SayiAdlari.Keys)})\s*(tane |adet |buyuk |kucuk )?(?:{sozcuk})");
            if (!m.Success) return null;
            string sayi = m.Groups[1].Value;
            return SayiAdlari.TryGetValue(sayi, out int n) ? n : int.Parse(sayi);
        }

        private static readonly (string Desen, YakitTipi Yakit)[] YakitSozcukleri =
        {
            ("dizel|mazot", YakitTipi.Dizel), ("benzin", YakitTipi.Benzin), ("hibrit|hybrid", YakitTipi.Hibrit),
            ("elektrik", YakitTipi.Elektrik), ("lpg", YakitTipi.LPG)
        };

        // Sözcük geçiyor ve ardından olumsuzluk gelmiyorsa true
        private static bool Istiyor(string metin, string desen) =>
            Regex.Matches(metin, $@"\b(?:{desen})\w*").Any(e => !OlumsuzMu(metin, e));

        // Sözcük geçiyor ama "istemiyorum / olmasın / değil" ile reddediliyorsa true
        private static bool Istemiyor(string metin, string desen) =>
            Regex.Matches(metin, $@"\b(?:{desen})\w*").Any(e => OlumsuzMu(metin, e));

        // Olumsuzluk sözcükten hemen sonra ya da bir kelime arayla gelir ("manuel vites istemiyorum")
        private static bool OlumsuzMu(string metin, Match eslesme) =>
            Regex.IsMatch(metin[(eslesme.Index + eslesme.Length)..],
                @"^(?:\s+\w+)?\s+(?:istemiyor|istemem|olmasin|degil)");


        private static Tercihler TercihleriBul(string istek)
        {
            string m = Sadelestir(istek);

            int? kisi = Adet(m, "kisi|yetiskin");
            int? valiz = Adet(m, "valiz|bavul");
            int? bagaj = valiz * ValizLitre;
            if (bagaj == null && Regex.IsMatch(m, @"bagaj|valiz|bavul|esya"))
                bagaj = 450;   // sayı verilmediyse "geniş bagaj" kabul edilir

            (decimal? butce, bool gunluk) = ButceBul(m);

            // "Manuel istemiyorum" demek otomatik istemek demektir (tersi de geçerli)
            VitesTipi? vites = Istiyor(m, "otomatik") || Istemiyor(m, "manuel|duz vites") ? VitesTipi.Otomatik
                : Istiyor(m, "manuel|duz vites") || Istemiyor(m, "otomatik") ? VitesTipi.Manuel
                : null;

            YakitTipi? yakit = YakitSozcukleri.Where(x => Istiyor(m, x.Desen))
                .Select(x => (YakitTipi?)x.Yakit).FirstOrDefault();
            var istenmeyen = YakitSozcukleri.Where(x => Istemiyor(m, x.Desen)).Select(x => x.Yakit).ToList();

            string? kategori = Istiyor(m, "suv|arazi") ? "suv"
                : Istiyor(m, "luks|prestij") ? "luks"
                : null;

            bool ucuz = Istiyor(m, "ucuz|ekonomik|hesapli|uygun fiyat");

            return new Tercihler(kisi, bagaj, butce, gunluk, vites, yakit, kategori, ucuz, istenmeyen);
        }

        // "10.000 TL", "10 bin lira", "bütçem 8000", "günlük 1500 ₺" gibi ifadeleri okur
        private static (decimal? Tutar, bool Gunluk) ButceBul(string m)
        {
            const string Sayi = @"(\d{1,3}(?:\.\d{3})+|\d+)(\s*bin)?";
            var eslesme = Regex.Match(m, Sayi + @"\s*(?:tl\b|lira|₺)");
            if (!eslesme.Success)
                eslesme = Regex.Match(m, @"butce\D{0,20}?" + Sayi);
            if (!eslesme.Success || !decimal.TryParse(eslesme.Groups[1].Value.Replace(".", ""), out decimal tutar))
                return (null, false);

            if (eslesme.Groups[2].Success) tutar *= 1000;
            if (tutar <= 0) return (null, false);

            // Tutarın hemen öncesinde "günlük" ya da sonrasında "/gün" varsa günlük bütçedir
            int bas = Math.Max(0, eslesme.Index - 20);
            string once = m[bas..eslesme.Index];
            string sonra = m[(eslesme.Index + eslesme.Length)..];
            bool gunluk = Regex.IsMatch(once, @"gunluk|gunde") || Regex.IsMatch(sonra, @"^\s*(/\s*gun|gunluk)");
            return (tutar, gunluk);
        }
    }
}
