using System.Net;
using System.Text;
using System.Text.Json;
using RentACar.Business.Oneri;
using RentACar.Entities;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Araç asistanı: yolculuk analizi, kural tabanlı motor, Gemini yanıt doğrulama ve yedeğe geçiş.</summary>
    public class AsistanTestleri
    {
        private static readonly DateTime Bas = new(2026, 12, 20);
        private static readonly DateTime Bit = new(2026, 12, 23);

        private static Arac Yap(int id, string kategori, decimal ucret, VitesTipi vites = VitesTipi.Otomatik) => new()
        {
            Id = id, Plaka = $"34 TST {id:000}", Marka = "Marka", Model = $"M{id}", Yil = 2024, GunlukUcret = ucret,
            VitesTipi = vites, Kategori = new Kategori { Ad = kategori }
        };

        private static readonly List<Arac> Araclar = new()
        {
            Yap(1, "Ekonomik", 900), Yap(2, "SUV", 1800), Yap(3, "Lüks", 3000)
        };

        // ---- Yolculuk analizi
        [Fact]
        public void Kar_ve_dag_yolculugu_tam_guvence_ve_kar_zinciri_onerir()
        {
            var (guvence, ek) = YolculukAnalizi.Analiz("Karlı yolda güvenli SUV");
            Assert.Equal("Tam Güvence", guvence);
            Assert.Contains("Kar Zinciri", ek);
        }

        [Fact]
        public void Uzun_yol_standart_guvence_onerir()
        {
            var (guvence, ek) = YolculukAnalizi.Analiz("Uzun yolculuk yapacağız");
            Assert.Equal("Standart Güvence", guvence);
            Assert.Empty(ek);
        }

        [Fact]
        public void Kisisel_veri_maskelenir()
        {
            string m = YolculukAnalizi.KisiselVeriyiMaskele("Ben ali@ornek.com, 0532 123 45 67, TC 10000000146");
            Assert.DoesNotContain("ali@", m);
            Assert.DoesNotContain("123 45 67", m);
            Assert.DoesNotContain("10000000146", m);
        }

        // ---- Kural tabanlı motor
        [Fact]
        public async Task Kural_motoru_ayni_sonuc_yapisini_dondurur()
        {
            var sonuc = await new KuralTabanliOneriServisi().OnerAsync(new OneriIstegi("Şehir içi ekonomik", Bas, Bit), Araclar);
            Assert.False(string.IsNullOrWhiteSpace(sonuc.Aciklama));
            Assert.NotEmpty(sonuc.DevamOnerileri);
            var ilk = sonuc.Oneriler[0];
            Assert.Equal(1, ilk.Arac.Id);   // en ucuz araç başta
            Assert.InRange(ilk.UyumPuani, 40, 98);
            Assert.NotEmpty(ilk.Gerekceler);
            Assert.NotNull(ilk.OnerilenGuvence);
        }

        [Fact]
        public async Task Kural_motoru_karli_yolda_tam_guvence_onerir()
        {
            var sonuc = await new KuralTabanliOneriServisi().OnerAsync(new OneriIstegi("Karlı yolda güvenli SUV", Bas, Bit), Araclar);
            Assert.Equal(2, sonuc.Oneriler[0].Arac.Id);
            Assert.All(sonuc.Oneriler, o => Assert.Equal("Tam Güvence", o.OnerilenGuvence));
        }

        [Fact]
        public async Task Kural_motoru_onceki_mesajlari_baglam_alir()
        {
            var gecmis = new[] { new SohbetMesaji(SohbetRolu.Kullanici, "Karlı yolda güvenli SUV"), new SohbetMesaji(SohbetRolu.Asistan, "Öneriler hazır") };
            var sonuc = await new KuralTabanliOneriServisi().OnerAsync(new OneriIstegi("Daha ekonomik", Bas, Bit, gecmis), Araclar);
            Assert.All(sonuc.Oneriler, o => Assert.Equal("Tam Güvence", o.OnerilenGuvence));   // "kar" bağlamı korundu
        }

        // ---- Gemini
        private sealed class SahteIstemci : HttpMessageHandler
        {
            public string? SonGovde;
            private readonly string _yanit;
            public SahteIstemci(string yanit) => _yanit = yanit;
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
            {
                SonGovde = await r.Content!.ReadAsStringAsync(c);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(_yanit, Encoding.UTF8, "application/json") };
            }
        }

        private static string GeminiYaniti(string icerikJson) =>
            JsonSerializer.Serialize(new { candidates = new[] { new { content = new { parts = new[] { new { text = icerikJson } } } } } });

        [Fact]
        public async Task Gemini_listede_olmayan_arac_idlerini_yok_sayar_ve_sema_ister()
        {
            string icerik = JsonSerializer.Serialize(new
            {
                aciklama = "Size uygun araçlar",
                oneriler = new object[]
                {
                    new { aracId = 999, uyumPuani = 99, gerekceler = new[] { "uydurma" }, onerilenGuvence = "Tam Güvence" },
                    new { aracId = 2, uyumPuani = 91, gerekceler = new[] { "Güvenli", "Geniş" }, onerilenGuvence = "Tam Güvence" }
                },
                devamOnerileri = new[] { "Daha ekonomik" }
            });
            var isleyici = new SahteIstemci(GeminiYaniti(icerik));
            var gemini = new GeminiOneriServisi("anahtar", istemci: new HttpClient(isleyici));

            var gecmis = Enumerable.Range(1, 10).Select(i => new SohbetMesaji(i % 2 == 1 ? SohbetRolu.Kullanici : SohbetRolu.Asistan, $"mesaj{i}")).ToList();
            var sonuc = await gemini.OnerAsync(new OneriIstegi("SUV", Bas, Bit, gecmis), Araclar);

            Assert.Single(sonuc.Oneriler);
            Assert.Equal(2, sonuc.Oneriler[0].Arac.Id);
            Assert.Equal(91, sonuc.Oneriler[0].UyumPuani);
            Assert.Equal("Tam Güvence", sonuc.Oneriler[0].OnerilenGuvence);
            Assert.Equal("Size uygun araçlar", sonuc.Aciklama);

            Assert.Contains("responseSchema", isleyici.SonGovde);
            Assert.Contains("application/json", isleyici.SonGovde);
            Assert.Contains("mesaj10", isleyici.SonGovde);
            Assert.DoesNotContain("mesaj3", isleyici.SonGovde);
        }

        // Model adına göre davranan sahte sunucu: hangi modellerin denendiğini de kaydeder
        private sealed class ModelliIstemci : HttpMessageHandler
        {
            public readonly List<string> Denenen = new();
            public Func<string, CancellationToken, Task<HttpStatusCode>> Davranis = (_, _) => Task.FromResult(HttpStatusCode.OK);
            public string? SonGovde;
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
            {
                string model = r.RequestUri!.Segments[^1].Split(':')[0];
                Denenen.Add(model);
                SonGovde = await r.Content!.ReadAsStringAsync(c);
                var kod = await Davranis(model, c);
                string icerik = "{\"aciklama\":\"a\",\"oneriler\":[],\"devamOnerileri\":[]}";
                return new HttpResponseMessage(kod) { Content = new StringContent(kod == HttpStatusCode.OK ? GeminiYaniti(icerik) : "{}", Encoding.UTF8, "application/json") };
            }
        }

        [Fact]
        public async Task Gemini_calisan_modeli_hatirlar_yavas_modeli_beklemez()
        {
            var sunucu = new ModelliIstemci
            {
                Davranis = async (m, c) =>
                {
                    if (m == "yavas") await Task.Delay(TimeSpan.FromSeconds(30), c);
                    return m == "mesgul" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
                }
            };
            var gemini = new GeminiOneriServisi("gizli-anahtar", "yavas", new HttpClient(sunucu), new[] { "mesgul", "calisan" }, TimeSpan.FromMilliseconds(150));
            var istek = new OneriIstegi("SUV", Bas, Bit);
            sunucu.Denenen.Clear();

            // Varsayılan ana model her zaman listede kalır; bu testte o da meşgul sayılır
            var eski = sunucu.Davranis;
            sunucu.Davranis = (m, c) => m == GeminiOneriServisi.VarsayilanModel ? Task.FromResult(HttpStatusCode.ServiceUnavailable) : eski(m, c);

            await gemini.OnerAsync(istek, Araclar);
            Assert.Equal(new[] { "yavas", GeminiOneriServisi.VarsayilanModel, "mesgul", "calisan" }, sunucu.Denenen);
            Assert.Equal(new[] { "zaman aşımı", "503", "503", "200" }, gemini.SonDenemeler.Select(d => d.Sonuc));
            Assert.DoesNotContain("gizli-anahtar", string.Join(" ", gemini.SonDenemeler));

            sunucu.Denenen.Clear();
            await gemini.OnerAsync(istek, Araclar);
            Assert.Equal(new[] { "calisan" }, sunucu.Denenen);   // ikinci istek doğrudan çalışan modele gider
        }

        [Fact]
        public async Task Gemini_dusunme_duzeyi_yalnizca_destekleyen_modele_gonderilir()
        {
            var sunucu = new ModelliIstemci();
            await new GeminiOneriServisi("a", "gemini-3.8-flash", new HttpClient(sunucu)).OnerAsync(new OneriIstegi("SUV", Bas, Bit), Araclar);
            Assert.Contains("\"thinkingLevel\":\"low\"", sunucu.SonGovde);
            await new GeminiOneriServisi("a", "gemini-2.5-flash", new HttpClient(sunucu)).OnerAsync(new OneriIstegi("SUV", Bas, Bit), Araclar);
            Assert.DoesNotContain("thinkingConfig", sunucu.SonGovde);
        }

        // ---- Seçici: zaman aşımı / hata → kural tabanlı motor
        private sealed class YavasMotor : IAracOneriServisi
        {
            public async Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> araclar, CancellationToken iptal)
            {
                await Task.Delay(TimeSpan.FromSeconds(30), iptal);
                return new OneriSonucu(new List<AracOnerisi>(), OneriMotoru.Gemini);
            }
        }

        private sealed class KotaMotoru : IAracOneriServisi
        {
            public Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> araclar, CancellationToken iptal) =>
                throw new HttpRequestException("kota", null, HttpStatusCode.TooManyRequests);
        }

        [Fact]
        public async Task Gemini_zaman_asimina_ugrarsa_kural_tabanli_motora_gecilir()
        {
            var secici = new OneriServisiSecici(new YavasMotor(), new KuralTabanliOneriServisi(), TimeSpan.FromMilliseconds(200));
            var sonuc = await secici.OnerAsync(new OneriIstegi("ekonomik", Bas, Bit), Araclar);
            Assert.Equal(OneriMotoru.KuralTabanli, sonuc.Motor);
            Assert.True(sonuc.YedegeGecildi);
            Assert.Contains("zamanında", sonuc.Not);
        }

        [Fact]
        public async Task Gemini_kotasi_dolarsa_kibar_not_ile_kural_tabanli_motora_gecilir()
        {
            var secici = new OneriServisiSecici(new KotaMotoru(), new KuralTabanliOneriServisi());
            var sonuc = await secici.OnerAsync(new OneriIstegi("ekonomik", Bas, Bit), Araclar);
            Assert.Equal(OneriMotoru.KuralTabanli, sonuc.Motor);
            Assert.Contains("kullanım sınırı", sonuc.Not);
        }

        [Fact]
        public async Task Kullanici_iptal_ederse_yedege_gecilmez()
        {
            using var cts = new CancellationTokenSource(100);
            var secici = new OneriServisiSecici(new YavasMotor(), new KuralTabanliOneriServisi());
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => secici.OnerAsync(new OneriIstegi("ekonomik", Bas, Bit), Araclar, cts.Token));
        }
    }
}
