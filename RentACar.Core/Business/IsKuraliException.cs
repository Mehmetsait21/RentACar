namespace RentACar.Business
{
    /// <summary>
    /// İş kuralı ihlallerinde fırlatılan özel hata sınıfı.
    /// Ör. "Bu araç şu anda kirada", "Bu plaka zaten kayıtlı".
    /// Exception'dan türer (kalıtım); UI bu tipi yakalayıp mesajı doğrudan
    /// kullanıcıya gösterebilir, beklenmeyen sistem hatalarından ayırt edebilir.
    /// </summary>
    public class IsKuraliException : Exception
    {
        public IsKuraliException(string mesaj)
            : base(mesaj)
        {
        }

        // İç hatayı (ör. veritabanı hatası) kaybetmeden sarmalamak için
        public IsKuraliException(string mesaj, Exception icHata)
            : base(mesaj, icHata)
        {
        }
    }
}
