using System.Security.Cryptography;

namespace RentACar.Business
{
    /// <summary>
    /// Parolaları güvenli saklamak için yardımcı sınıf.
    /// PBKDF2 (Rfc2898DeriveBytes) + hesaba özel rastgele tuz kullanır; parola hiçbir zaman düz metin saklanmaz.
    /// Neden tuz? Aynı parolayı kullanan iki kişinin özeti farklı çıkar ve hazır "özet tabloları" işe yaramaz.
    /// </summary>
    public static class ParolaGuvenligi
    {
        public const int EnAzUzunluk = 8;

        private const int TuzBayti = 16;
        private const int HashBayti = 32;
        private const int Yineleme = 210_000;   // iş yükü: kaba kuvvet denemelerini yavaşlatır

        /// <summary>Parola kuralı: en az 8 karakter. Kurala uymazsa IsKuraliException fırlatır.</summary>
        public static void KuraliKontrolEt(string? parola)
        {
            if (string.IsNullOrEmpty(parola) || parola.Length < EnAzUzunluk)
                throw new IsKuraliException($"Parola en az {EnAzUzunluk} karakter olmalıdır.");
        }

        /// <summary>Parola için yeni rastgele tuz üretir ve (özet, tuz) çiftini Base64 metin olarak döndürür.</summary>
        public static (string Hash, string Tuz) Uret(string parola)
        {
            byte[] tuz = RandomNumberGenerator.GetBytes(TuzBayti);
            byte[] hash = Ozetle(parola, tuz);
            return (Convert.ToBase64String(hash), Convert.ToBase64String(tuz));
        }

        /// <summary>Girilen parolanın kayıtlı özetle eşleşip eşleşmediğini kontrol eder.</summary>
        public static bool Dogrula(string parola, string kayitliHash, string kayitliTuz)
        {
            try
            {
                byte[] beklenen = Convert.FromBase64String(kayitliHash);
                byte[] hesaplanan = Ozetle(parola, Convert.FromBase64String(kayitliTuz));
                // Sabit zamanlı karşılaştırma: sürenin farkından parola tahmin edilemesin
                return CryptographicOperations.FixedTimeEquals(beklenen, hesaplanan);
            }
            catch (FormatException)
            {
                return false;   // bozuk kayıt: giriş reddedilir
            }
        }

        private static byte[] Ozetle(string parola, byte[] tuz) =>
            Rfc2898DeriveBytes.Pbkdf2(parola, tuz, Yineleme, HashAlgorithmName.SHA256, HashBayti);
    }
}
