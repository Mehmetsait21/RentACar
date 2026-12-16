namespace RentACar.UI
{
    /// <summary>
    /// Ana pencerede sayfa olarak açılan formların arayüzü (interface).
    /// Sayfa her ekrana geldiğinde ana pencere bu metodu çağırır; böylece başka sayfada
    /// yapılan değişiklikler (yeni müşteri, yeni kategori...) listelere yansır.
    /// </summary>
    public interface ISayfa
    {
        void SayfaGosterildi();
    }
}