namespace RentACar.Business.Odemeler
{
    /// <summary>
    /// Ödeme sırasında kısa süre bellekte duran kart bilgisi. Entity DEĞİLDİR: veritabanına, günlüğe ya da PDF'e yazılmaz.
    /// Bilgiler string yerine char dizisinde tutulur; çünkü dizi, işlem bitince (Dispose) sıfırlanabilir, string sıfırlanamaz.
    /// </summary>
    public sealed class KartBilgisi : IDisposable
    {
        private readonly char[] _numara, _sonKullanma, _cvv;

        public KartBilgisi(string? adSoyad, string? numara, string? sonKullanma, string? cvv)
        {
            AdSoyad = adSoyad?.Trim() ?? string.Empty;
            _numara = Rakamlar(numara);
            _sonKullanma = (sonKullanma ?? string.Empty).Trim().ToCharArray();
            _cvv = (cvv ?? string.Empty).Trim().ToCharArray();
        }

        public string AdSoyad { get; private set; }

        // internal: kart bilgisini yalnızca iş katmanı (doğrulayıcı ve demo banka) okuyabilir
        internal ReadOnlySpan<char> Numara => _numara;
        internal ReadOnlySpan<char> SonKullanma => _sonKullanma;
        internal ReadOnlySpan<char> Cvv => _cvv;

        /// <summary>Bellekteki kart bilgisini siler.</summary>
        public void Dispose()
        {
            Array.Clear(_numara);
            Array.Clear(_sonKullanma);
            Array.Clear(_cvv);
            AdSoyad = string.Empty;
        }

        // Yanlışlıkla bir mesaja ya da günlüğe eklenirse bile içeriği görünmesin
        public override string ToString() => "Kart bilgisi (gizli)";

        private static char[] Rakamlar(string? metin) => (metin ?? string.Empty).Where(c => c != ' ').ToArray();
    }
}
