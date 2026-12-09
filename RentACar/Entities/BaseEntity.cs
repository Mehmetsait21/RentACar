namespace RentACar.Entities
{
    /// <summary>
    /// Tüm varlıkların (entity) türediği ortak temel sınıf.
    /// Kalıtım sayesinde Id ve OlusturmaTarihi her sınıfta tekrar yazılmaz.
    /// abstract: tek başına nesnesi oluşturulamaz, sadece miras alınır.
    /// </summary>
    public abstract class BaseEntity
    {
        // Birincil anahtar (veritabanı otomatik artırır)
        public int Id { get; set; }

        // Kaydın oluşturulduğu an; nesne yaratılırken otomatik atanır
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        /// <summary>
        /// Alt sınıfların ortak kullandığı doğrulama yardımcısı.
        /// protected: sadece bu sınıf ve ondan türeyenler erişebilir.
        /// </summary>
        protected static string BosOlamaz(string? deger, string alanAdi)
        {
            if (string.IsNullOrWhiteSpace(deger))
                throw new ArgumentException($"{alanAdi} boş olamaz.");

            // Baştaki/sondaki boşlukları temizleyip döndür
            return deger.Trim();
        }
    }
}
