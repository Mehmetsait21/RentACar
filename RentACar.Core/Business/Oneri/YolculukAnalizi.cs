using System.Globalization;
using System.Text.RegularExpressions;

namespace RentACar.Business.Oneri
{
    /// <summary>
    /// Yolculuk türünden güvence ve ek hizmet önerir (iki motor da aynı kuralı kullanır):
    /// kar/dağ → Tam Güvence + Kar Zinciri, uzun yol → Standart Güvence.
    /// </summary>
    public static class YolculukAnalizi
    {
        public const string TemelGuvence = "Temel Güvence";
        public const string StandartGuvence = "Standart Güvence";
        public const string TamGuvence = "Tam Güvence";
        public const string KarZinciri = "Kar Zinciri";

        private static readonly CultureInfo Tr = new("tr-TR");

        /// <summary>Küçük harfe çevirip Türkçe karakterleri sadeleştirir (aramalar kolay olsun diye).</summary>
        public static string Sadelestir(string metin) => metin.ToLower(Tr)
            .Replace('ı', 'i').Replace('ş', 's').Replace('ç', 'c')
            .Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('â', 'a');

        /// <summary>İstek metninden (önerilen güvence adı, önerilen ek hizmet adları) çıkarır.</summary>
        public static (string? Guvence, IReadOnlyList<string> EkHizmetler) Analiz(string metin)
        {
            string m = Sadelestir(metin);
            if (Regex.IsMatch(m, @"\b(kar|karli|karda|buz|buzlu|kayak|dag|daga|dagda|uludag|erciyes|palandoken|kis)\w*"))
                return (TamGuvence, new[] { KarZinciri });
            if (Regex.IsMatch(m, @"uzun yol|sehirler ?arasi|sehirlerarasi|yolculuk|tatil|gezi|seyahat|bodrum|antalya|izmir|ankara"))
                return (StandartGuvence, Array.Empty<string>());
            return (null, Array.Empty<string>());
        }

        /// <summary>
        /// Yapay zekâya gitmeden önce yazıdaki telefon, e-posta ve uzun sayı dizilerini (TC no vb.) gizler;
        /// kişisel veri hiçbir zaman dışarı gönderilmez.
        /// </summary>
        public static string KisiselVeriyiMaskele(string metin)
        {
            metin = Regex.Replace(metin, @"[\w.+-]+@[\w-]+\.[\w.-]+", "[e-posta]");
            metin = Regex.Replace(metin, @"(?<!\d)(?:\+?90\s*)?0?\s?5\d{2}[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)", "[telefon]");
            metin = Regex.Replace(metin, @"(?<![\d.])\d{10,11}(?![\d.])", "[numara]");
            return metin;
        }
    }
}
