using System.Globalization;
using RentACar.Entities;

namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>
    /// Fabrika (Factory) sınıfı: kategoriye bakıp doğru fiyat hesaplayıcıyı üretir.
    /// Böylece "hangi kategori hangi sınıfla hesaplanır" kararı tek bir yerde toplanır.
    /// </summary>
    public static class FiyatHesaplayiciFabrikasi
    {
        // Türkçe karakterlerin (I/ı, İ/i) doğru küçültülmesi için Türkçe kültür kullanılır
        private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

        public static IFiyatHesaplayici Olustur(Kategori kategori)
        {
            if (kategori == null)
                throw new ArgumentNullException(nameof(kategori), "Aracın kategorisi bulunamadı.");

            return Olustur(kategori.Ad);
        }

        public static IFiyatHesaplayici Olustur(string kategoriAdi)
        {
            string ad = (kategoriAdi ?? string.Empty).Trim().ToLower(Turkce);

            // Dönüş tipi arayüzdür; çağıran taraf gerçek sınıfı bilmek zorunda değildir
            return ad switch
            {
                "ekonomik" => new EkonomikFiyatHesaplayici(),
                "orta sınıf" => new OrtaSinifFiyatHesaplayici(),
                "suv" => new SuvFiyatHesaplayici(),
                "lüks" => new LuksFiyatHesaplayici(),
                // Sonradan eklenen bilinmeyen kategoriler standart fiyatla hesaplanır
                _ => new OrtaSinifFiyatHesaplayici()
            };
        }
    }
}
