namespace RentACar.UI
{
    /// <summary>
    /// Formlar arası haberleşme: bir formda yapılan değişikliği, açık olan diğer formlara duyurur.
    /// Gönderen form alıcıyı tanımak zorunda kalmaz (örn. Kiralama formu Araç formunu bilmez).
    /// </summary>
    public static class FormBildirici
    {
        /// <summary>Kiralama başlatıldığında, iptal edildiğinde veya teslim alındığında tetiklenir (araç durumu değişmiştir).</summary>
        public static event Action? KiralamaDegisti;

        /// <summary>Bir kiralamaya ödeme alındığında tetiklenir (tahsilat tutarı değişmiştir).</summary>
        public static event Action? OdemeDegisti;

        public static void KiralamaDegistiBildir() => KiralamaDegisti?.Invoke();

        public static void OdemeDegistiBildir() => OdemeDegisti?.Invoke();
    }
}
