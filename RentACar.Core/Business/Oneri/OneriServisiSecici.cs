using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>
    /// Motor seçici: Gemini varsa onu kullanır; yoksa ya da hata verirse otomatik olarak
    /// kural tabanlı motora geçer. Kendisi de IAracOneriServisi olduğu için çağıran taraf farkı bilmez.
    /// </summary>
    public sealed class OneriServisiSecici : IAracOneriServisi
    {
        public const int EnFazlaMetinUzunlugu = 500;

        /// <summary>Gemini'ye tanınan toplam süre (tüm yedek modeller dahil); dolunca kural tabanlı motora geçilir.</summary>
        public static readonly TimeSpan VarsayilanGeminiSuresi = TimeSpan.FromSeconds(20);

        private readonly IAracOneriServisi? _gemini;
        private readonly IAracOneriServisi _yedek;
        private readonly TimeSpan _geminiSuresi;

        public OneriServisiSecici(IAracOneriServisi? gemini, IAracOneriServisi yedek, TimeSpan? geminiSuresi = null)
        {
            _gemini = gemini;
            _yedek = yedek;
            _geminiSuresi = geminiSuresi ?? VarsayilanGeminiSuresi;
        }

        public async Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> musaitAraclar,
            CancellationToken iptal = default)
        {
            if (string.IsNullOrWhiteSpace(istek.Metin))
                throw new IsKuraliException("Lütfen nasıl bir araç aradığınızı yazın.");
            if (istek.Metin.Length > EnFazlaMetinUzunlugu)
                throw new IsKuraliException($"İsteğiniz en fazla {EnFazlaMetinUzunlugu} karakter olabilir.");
            if (istek.Bitis.Date < istek.Baslangic.Date)
                throw new IsKuraliException("Dönüş tarihi alış tarihinden önce olamaz.");

            if (musaitAraclar.Count == 0)
                return new OneriSonucu(new List<AracOnerisi>(), OneriMotoru.KuralTabanli,
                    "Seçilen tarihlerde müsait araç yok.")
                { Aciklama = "Seçilen tarihlerde müsait araç bulunamadı. Farklı tarihler deneyebilirsiniz." };

            string? neden = _gemini == null ? "GEMINI_API_KEY tanımlı değil." : null;
            if (_gemini != null)
            {
                // Gemini'ye süre sınırı: kullanıcı iptali ayrı, süre dolması ayrı işlenir
                using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
                sure.CancelAfter(_geminiSuresi);
                try
                {
                    return await _gemini.OnerAsync(istek, musaitAraclar, sure.Token).ConfigureAwait(false);
                }
                // Kullanıcı vazgeçtiyse yedeğe geçilmez; zaman aşımı, kota ve diğer her hatada geçilir
                catch (Exception ex) when (!iptal.IsCancellationRequested)
                {
                    // Kullanıcıya teknik ayrıntı değil, kibar bir not gösterilir
                    neden = ex switch
                    {
                        HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } =>
                            "Yapay zekâ kullanım sınırına ulaşıldı; öneriler çevrimdışı asistanla hazırlandı.",
                        OperationCanceledException =>
                            "Yapay zekâ zamanında yanıt vermedi; öneriler çevrimdışı asistanla hazırlandı.",
                        HttpRequestException =>
                            "Yapay zekâya şu an ulaşılamadı; öneriler çevrimdışı asistanla hazırlandı.",
                        _ => "Yapay zekâ yanıtı kullanılamadı; öneriler çevrimdışı asistanla hazırlandı."
                    };
                }
            }

            var sonuc = await _yedek.OnerAsync(istek, musaitAraclar, iptal).ConfigureAwait(false);
            return sonuc with { Not = neden, YedegeGecildi = _gemini != null };
        }
    }


    /// <summary>Fabrika: ortam değişkenine bakıp uygun öneri servisini kurar.</summary>
    public static class OneriServisiFabrikasi
    {
        public static IAracOneriServisi Olustur()
        {
            // Anahtar sadece ortam değişkeninden okunur; repoda hiçbir yerde tutulmaz
            string? anahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

            IAracOneriServisi? gemini = string.IsNullOrWhiteSpace(anahtar)
                ? null
                : new GeminiOneriServisi(anahtar, Environment.GetEnvironmentVariable("GEMINI_MODEL"));

            return new OneriServisiSecici(gemini, new KuralTabanliOneriServisi());
        }

    }
}
