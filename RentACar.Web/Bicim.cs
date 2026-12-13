using System.Globalization;
using RentACar.Entities;

namespace RentACar.Web
{
    /// <summary>Sayfalarda ortak kullanılan biçimlendirme yardımcıları.</summary>
    public static class Bicim
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        /// <summary>Araç kartı görselinin kategoriye göre renk sınıfı.</summary>
        public static string KategoriRengi(string kategori) => kategori.Trim().ToLowerInvariant() switch
        {
            "ekonomik" => "kat-ekonomik",
            "orta sınıf" => "kat-orta",
            "suv" => "kat-suv",
            "lüks" => "kat-luks",
            _ => "kat-orta"
        };

        /// <summary>Kart üzerindeki durum etiketinin CSS sınıfı.</summary>
        public static string DurumSinifi(AracDurumu durum) => durum switch
        {
            AracDurumu.Musait => "musait",
            AracDurumu.Kirada => "kirada",
            AracDurumu.Bakimda => "bakimda",
            _ => string.Empty
        };

        /// <summary>wwwroot klasörünün yolu (Program.cs başlangıçta ayarlar).</summary>
        public static string WebRoot { get; set; } = string.Empty;

        /// <summary>
        /// Aracın fotoğrafı wwwroot/images/araclar altında plakaya göre adlandırılmıştır (34-ABC-101.jpg).
        /// Dosya yoksa null döner ve sayfa SVG araç simgesini gösterir.
        /// </summary>
        public static string? GorselYolu(Arac arac)
        {
            string dosya = arac.Plaka.Replace(' ', '-') + ".jpg";
            string tam = Path.Combine(WebRoot, "images", "araclar", dosya);
            return File.Exists(tam) ? "/images/araclar/" + dosya : null;
        }

        /// <summary>Kategoriye göre tipik koltuk sayısı ve bagaj hacmi (litre). Veritabanında bu alan yoktur; vitrin bilgisidir.</summary>
        public static (int Koltuk, int Bagaj) KoltukBagaj(string kategori) => kategori.Trim().ToLowerInvariant() switch
        {
            "ekonomik" => (5, 330),
            "orta sınıf" => (5, 480),
            "suv" => (5, 560),
            "lüks" => (5, 520),
            _ => (5, 400)
        };

        public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

        public static string DurumYazisi(AracDurumu durum) => durum switch
        {
            AracDurumu.Musait => "Müsait",
            AracDurumu.Kirada => "Kirada",
            AracDurumu.Bakimda => "Bakımda",
            _ => durum.ToString()
        };

        /// <summary>Durum rozetinin Bootstrap renk sınıfı.</summary>
        public static string DurumRozeti(AracDurumu durum) => durum switch
        {
            AracDurumu.Musait => "text-bg-success",
            AracDurumu.Kirada => "text-bg-warning",
            AracDurumu.Bakimda => "text-bg-danger",
            _ => "text-bg-secondary"
        };
    }
}
