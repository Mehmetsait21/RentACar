namespace RentACar.Business.Odemeler
{
    /// <summary>Kart alanlarının doğrulaması. Her metot hata yoksa null, varsa kullanıcıya gösterilecek nedeni döndürür.</summary>
    public static class KartDogrulayici
    {
        public const int NumaraUzunlugu = 16, CvvUzunlugu = 3;

        /// <summary>
        /// Luhn kontrolü: sağdan başlayarak her ikinci rakam 2 ile çarpılır (9'u geçerse 9 çıkarılır);
        /// tüm rakamların toplamı 10'a bölünüyorsa numara geçerlidir. Yanlış yazılan tek rakamı yakalar.
        /// </summary>
        public static bool LuhnGecerli(ReadOnlySpan<char> numara)
        {
            if (numara.IsEmpty) return false;
            int toplam = 0;
            bool ikiyeKatla = false;
            for (int i = numara.Length - 1; i >= 0; i--)
            {
                if (!char.IsAsciiDigit(numara[i])) return false;
                int rakam = numara[i] - '0';
                if (ikiyeKatla && (rakam *= 2) > 9) rakam -= 9;
                toplam += rakam;
                ikiyeKatla = !ikiyeKatla;
            }
            return toplam % 10 == 0;
        }

        public static string? AdHatasi(KartBilgisi kart) =>
            kart.AdSoyad.Length < 3 ? "Kart üzerindeki adı yazın." : null;

        public static string? NumaraHatasi(KartBilgisi kart)
        {
            if (kart.Numara.Length != NumaraUzunlugu) return "Kart numarası 16 haneli olmalıdır.";
            // Tamamı sıfır olan numara Luhn'dan geçer ama kart numarası değildir
            return kart.Numara[0] != '0' && LuhnGecerli(kart.Numara) ? null : "Kart numarası geçersiz, rakamları kontrol edin.";
        }

        /// <summary>AA/YY biçimini ve tarihi denetler. Kart, üzerinde yazan ayın son gününe kadar geçerlidir.</summary>
        public static string? SonKullanmaHatasi(KartBilgisi kart, DateTime bugun)
        {
            ReadOnlySpan<char> s = kart.SonKullanma;
            if (s.Length != 5 || s[2] != '/' || !char.IsAsciiDigit(s[0]) || !char.IsAsciiDigit(s[1]) || !char.IsAsciiDigit(s[3]) || !char.IsAsciiDigit(s[4]))
                return "Son kullanma tarihini AA/YY biçiminde yazın.";
            int ay = (s[0] - '0') * 10 + (s[1] - '0'), yil = 2000 + (s[3] - '0') * 10 + (s[4] - '0');
            if (ay is < 1 or > 12) return "Ay 01 ile 12 arasında olmalıdır.";
            return new DateTime(yil, ay, 1).AddMonths(1) <= bugun.Date ? "Kartın son kullanma tarihi geçmiş." : null;
        }

        public static string? CvvHatasi(KartBilgisi kart)
        {
            bool gecerli = kart.Cvv.Length == CvvUzunlugu;
            foreach (char c in kart.Cvv) gecerli &= char.IsAsciiDigit(c);
            return gecerli ? null : "CVV 3 rakam olmalıdır.";
        }

        /// <summary>İlk hatayı döndürür; bütün alanlar geçerliyse null.</summary>
        public static string? IlkHata(KartBilgisi kart, DateTime bugun) =>
            AdHatasi(kart) ?? NumaraHatasi(kart) ?? SonKullanmaHatasi(kart, bugun) ?? CvvHatasi(kart);
    }
}
