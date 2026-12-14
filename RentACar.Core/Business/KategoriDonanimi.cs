namespace RentACar.Business
{
    /// <summary>
    /// Kategoriye göre tipik koltuk sayısı ve bagaj hacmi (litre).
    /// Veritabanında bu alanlar yoktur; web kartları ve öneri motorları bu tabloyu ortak kullanır.
    /// </summary>
    public static class KategoriDonanimi
    {
        public static (int Koltuk, int Bagaj) Getir(string kategori) => kategori.Trim().ToLowerInvariant() switch
        {
            "ekonomik" => (5, 330),
            "orta sınıf" => (5, 480),
            "suv" => (5, 560),
            "lüks" => (5, 520),
            _ => (5, 400)
        };
    }
}
