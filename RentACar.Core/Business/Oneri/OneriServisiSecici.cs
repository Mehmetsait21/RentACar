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

        private readonly IAracOneriServisi? _gemini;
        private readonly IAracOneriServisi _yedek;

        public OneriServisiSecici(IAracOneriServisi? gemini, IAracOneriServisi yedek)
        {
            _gemini = gemini;
            _yedek = yedek;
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
                    "Seçilen tarihlerde müsait araç yok.");

            string neden = "GEMINI_API_KEY tanımlı değil.";
            if (_gemini != null)
            {
                try
                {
                    return await _gemini.OnerAsync(istek, musaitAraclar, iptal).ConfigureAwait(false);
                }
                // Kullanıcı vazgeçtiyse yedeğe geçilmez; zaman aşımı dahil diğer her hatada geçilir
                catch (Exception ex) when (!iptal.IsCancellationRequested)
                {
                    neden = ex switch
                    {
                        HttpRequestException { StatusCode: not null } => ex.Message,   // Google'ın kısa mesajını içerir
                        HttpRequestException => "Gemini'ye bağlanılamadı.",
                        TaskCanceledException => "Gemini zamanında yanıt vermedi.",
                        _ => "Gemini yanıtı kullanılamadı."
                    };
                }
            }

            var sonuc = await _yedek.OnerAsync(istek, musaitAraclar, iptal).ConfigureAwait(false);
            return sonuc with { Not = neden };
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
