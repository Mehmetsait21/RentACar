namespace RentACar.UI
{
    /// <summary>
    /// Formlar arası haberleşme: bir formda yapılan değişikliği, açık olan diğer formlara duyurur.
    /// Gönderen form alıcıyı tanımak zorunda kalmaz (örn. Kiralama formu Araç formunu bilmez).
    /// </summary>
    public static class FormBildirici
    {
        /// <summary>Kiralama başlatıldığında veya iptal edildiğinde tetiklenir (araç durumu değişmiştir).</summary>
        public static event Action? KiralamaDegisti;

        public static void KiralamaDegistiBildir() => KiralamaDegisti?.Invoke();
    }
}
