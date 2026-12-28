using System.Text.RegularExpressions;
using RentACar.DataAccess;

namespace RentACar.Business
{
    /// <summary>
    /// Beklenmeyen hataları günlük dosyasına yazar: %LocalAppData%\TaysiRentACar\Gunluk\gunluk-2026-12-22.txt
    /// Gizlilik: API anahtarı, kart numarası ve kişisel bilgi (TC, telefon, e-posta) yazılmadan önce yıldızlanır.
    /// </summary>
    public static class Gunluk
    {
        private const int SaklanacakGun = 30;
        private static readonly object Kilit = new();   // iki iş parçacığı aynı anda yazmasın

        /// <summary>Hatayı yazar ve dosyanın yolunu döndürür. Yazılamazsa null döner; günlük yüzünden asla yeni hata çıkmaz.</summary>
        public static string? HataYaz(string kaynak, Exception hata, string? klasor = null)
        {
            try
            {
                klasor ??= UygulamaYollari.GunlukKlasoru;
                string dosya = Path.Combine(klasor, $"gunluk-{DateTime.Now:yyyy-MM-dd}.txt");
                string kayit = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {kaynak}{Environment.NewLine}{Temizle(hata.ToString())}{Environment.NewLine}{Environment.NewLine}";
                lock (Kilit)
                {
                    Directory.CreateDirectory(klasor);
                    File.AppendAllText(dosya, kayit);
                    EskileriSil(klasor);
                }
                return dosya;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Gizli ve kişisel bilgileri yıldızlar.</summary>
        public static string Temizle(string metin)
        {
            string? anahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(anahtar)) metin = metin.Replace(anahtar.Trim(), "***");
            metin = Regex.Replace(metin, @"AIza[\w-]{10,}|(?<=[?&]key=)[^&\s]+", "***");           // Google anahtarı biçimi
            metin = Regex.Replace(metin, @"[\w.+-]+@[\w-]+(\.[\w-]+)+", "***@***");                // e-posta
            metin = Regex.Replace(metin, @"(?<!\d)\d(?:[ -]?\d){12,18}(?!\d)", "***");                    // kart numarası (zaten yazılmaz; ek önlem)
            return Regex.Replace(metin, @"(?<!\d)(\+?90[ -]?)?0?5\d{2}[ -]?\d{3}[ -]?\d{2}[ -]?\d{2}(?!\d)|(?<!\d)\d{11}(?!\d)", "***");   // telefon, TC
        }

        private static void EskileriSil(string klasor)
        {
            foreach (string eski in Directory.GetFiles(klasor, "gunluk-*.txt"))
                if (File.GetLastWriteTime(eski) < DateTime.Now.AddDays(-SaklanacakGun)) File.Delete(eski);
        }
    }
}
