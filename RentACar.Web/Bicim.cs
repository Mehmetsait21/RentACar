using System.Globalization;
using RentACar.Entities;

namespace RentACar.Web
{
    /// <summary>Sayfalarda ortak kullanılan biçimlendirme yardımcıları.</summary>
    public static class Bicim
    {
        private static readonly CultureInfo Tr = new("tr-TR");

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
