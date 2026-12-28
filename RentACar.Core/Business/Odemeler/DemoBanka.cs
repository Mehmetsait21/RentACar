namespace RentACar.Business.Odemeler
{
    /// <summary>Kart reddedildiğinde fırlatılır. Normal bir iş kuralı hatasıdır; kullanıcı başka kartla tekrar deneyebilir.</summary>
    public sealed class KartReddedildiException : IsKuraliException
    {
        public KartReddedildiException() : base("Kart reddedildi. Ödeme alınmadı ve kayıt yapılmadı; başka bir kartla tekrar deneyebilirsiniz.")
        {
        }
    }

    /// <summary>
    /// Banka simülasyonu (DEMO): internete bağlanmaz, para çekmez. "Reddedilen" test numarası dışında
    /// doğrulamadan geçen her kartı onaylar.
    /// </summary>
    public static class DemoBanka
    {
        // Herkese açık, gerçek bir hesaba bağlı olmayan test numaraları
        public const string TestKarti = "4242 4242 4242 4242";
        public const string ReddedilenTestKarti = "4000 0000 0000 0002";

        internal static void Onayla(KartBilgisi kart)
        {
            if (kart.Numara.SequenceEqual(ReddedilenTestKarti.Replace(" ", "")))
                throw new KartReddedildiException();
        }
    }
}
