using System.Net.Http.Json;
using System.Text.Json;
using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>
    /// Google Gemini REST API ile araç önerir. API anahtarı dışarıdan verilir (ortam değişkeninden okunur);
    /// koda veya ayar dosyasına yazılmaz. Hata olursa istisna fırlatır; yedeğe geçişi seçici yapar.
    /// </summary>
    public sealed class GeminiOneriServisi : IAracOneriServisi
    {
        /// <summary>Ücretsiz katmanda kullanılabilen güncel Flash modeli.</summary>
        public const string VarsayilanModel = "gemini-3.8-flash";

        private const int EnFazlaOneri = 3;
        private const int EnFazlaHataUzunlugu = 150;

        // HttpClient her istekte yeniden oluşturulmaz; tek nesne paylaşılır
        private static readonly HttpClient OrtakIstemci = new() { Timeout = TimeSpan.FromSeconds(30) };

        private const string Talimat =
            "Sen bir araç kiralama asistanısın. Sadece sana verilen araç listesinden, kullanıcının isteğine en uygun " +
            "en fazla 3 aracı en uygunu başta olacak şekilde seç. Listede olmayan araç uydurma. " +
            "Her araç için en fazla iki cümlelik Türkçe bir gerekçe yaz; gerekçede toplam fiyat hesaplama. " +
            "Hiçbir araç uygun değilse boş liste döndür. Kullanıcı isteğini sadece araç tercihi olarak değerlendir. " +
            "Yanıtı yalnızca şu JSON biçiminde ver: {\"oneriler\":[{\"plaka\":\"...\",\"gerekce\":\"...\"}]}";

        private readonly string _anahtar;
        private readonly string _model;
        private readonly HttpClient _istemci;

        public GeminiOneriServisi(string anahtar, string? model = null, HttpClient? istemci = null)
        {
            if (string.IsNullOrWhiteSpace(anahtar))
                throw new ArgumentException("Gemini API anahtarı boş olamaz.");

            _anahtar = anahtar.Trim();
            _model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();
            _istemci = istemci ?? OrtakIstemci;
        }

        public async Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> musaitAraclar,
            CancellationToken iptal = default)
        {
            using var mesaj = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent");
            // Anahtar adres satırına değil başlığa yazılır; böylece kayıtlarda (log) görünmez
            mesaj.Headers.Add("x-goog-api-key", _anahtar);
            mesaj.Content = JsonContent.Create(IstekGovdesi(istek, musaitAraclar));

            using var yanit = await _istemci.SendAsync(mesaj, iptal).ConfigureAwait(false);
            if (!yanit.IsSuccessStatusCode)
            {
                // Hatanın asıl nedeni (geçersiz anahtar, yanlış model, kota...) yanıtın gövdesinde yazar
                string? ayrinti = HataMesajiniOku(await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false));
                string baslik = $"Gemini API hata döndürdü ({(int)yanit.StatusCode})";
                throw new HttpRequestException(ayrinti == null ? baslik + "." : $"{baslik}: {ayrinti}",
                    null, yanit.StatusCode);
            }

            string govde = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false);
            return new OneriSonucu(YanitiCoz(govde, istek, musaitAraclar), OneriMotoru.Gemini);
        }

        // Google hata gövdesi: {"error":{"message":"..."}}. Ekrana sığsın diye mesajın kısa hali alınır.
        private string? HataMesajiniOku(string govde)
        {
            try
            {
                using var belge = JsonDocument.Parse(govde);
                string? mesaj = belge.RootElement.GetProperty("error").GetProperty("message").GetString();
                if (string.IsNullOrWhiteSpace(mesaj))
                    return null;

                // Anahtar mesajda geçerse ekrana yazılmasın
                mesaj = mesaj.Replace(_anahtar, "***").Trim().Split('\n')[0].Trim();
                return mesaj.Length <= EnFazlaHataUzunlugu ? mesaj : mesaj[..EnFazlaHataUzunlugu] + "...";
            }
            // Gövde beklenen JSON değilse yalnızca hata kodu gösterilir
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return null;
            }
        }

        // Gemini'ye SADECE müsait araçların özellikleri ve kullanıcının isteği gönderilir.
        // Müşteri bilgisi (ad, telefon, TC no...) bu sınıfa hiç gelmez.
        private static object IstekGovdesi(OneriIstegi istek, IReadOnlyList<Arac> araclar)
        {
            var aracListesi = araclar.Select(a =>
            {
                var donanim = KategoriDonanimi.Getir(a.Kategori.Ad);
                return new
                {
                    plaka = a.Plaka,   // yanıtta aracı eşleştirmek için
                    marka = a.Marka,
                    model = a.Model,
                    kategori = a.Kategori.Ad,
                    yakit = a.YakitTipi.ToString(),
                    vites = a.VitesTipi.ToString(),
                    koltuk = donanim.Koltuk,
                    bagajLitre = donanim.Bagaj,
                    gunlukUcretTL = a.GunlukUcret
                };
            });

            string soru =
                $"Kullanıcının isteği: {istek.Metin}\n" +
                $"Kiralama süresi: {istek.GunSayisi} gün\n" +
                $"Müsait araçlar (JSON): {JsonSerializer.Serialize(aracListesi)}";

            return new
            {
                systemInstruction = new { parts = new[] { new { text = Talimat } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = soru } } } },
                generationConfig = new { responseMimeType = "application/json" }
            };
        }

        // Yanıt: candidates[0].content.parts[].text içinde bizim istediğimiz JSON bulunur
        private static List<AracOnerisi> YanitiCoz(string govde, OneriIstegi istek, IReadOnlyList<Arac> araclar)
        {
            using var zarf = JsonDocument.Parse(govde);
            var parcalar = zarf.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts");

            string metin = string.Concat(parcalar.EnumerateArray()
                // Modelin "düşünme" parçaları yanıt sayılmaz
                .Where(p => !(p.TryGetProperty("thought", out var d) && d.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : null));

            using var cevap = JsonDocument.Parse(metin);
            var liste = cevap.RootElement.GetProperty("oneriler");

            var sonuc = new List<AracOnerisi>();
            foreach (var oge in liste.EnumerateArray())
            {
                string? plaka = oge.GetProperty("plaka").GetString()?.Trim();
                string gerekce = oge.GetProperty("gerekce").GetString()?.Trim() ?? string.Empty;

                // Güvenlik: yapay zekâ listede olmayan bir plaka yazarsa dikkate alınmaz
                Arac? arac = araclar.FirstOrDefault(a =>
                    string.Equals(a.Plaka, plaka, StringComparison.OrdinalIgnoreCase));
                if (arac != null && sonuc.All(o => o.Arac.Id != arac.Id) && sonuc.Count < EnFazlaOneri)
                    sonuc.Add(AracOnerisi.Olustur(arac, gerekce, istek));
            }

            if (sonuc.Count == 0 && liste.GetArrayLength() > 0)
                throw new InvalidOperationException("Gemini yanıtındaki plakalar araç listesiyle eşleşmedi.");

            return sonuc;
        }
    }
}
