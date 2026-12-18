namespace RentACar.Business.Vitrin
{
    /// <summary>Şube bilgisi. Veri Core içindeki subeler.json dosyasından gelir (web ve masaüstü ortak).</summary>
    public class Sube
    {
        public string Id { get; init; } = string.Empty;
        public string Ad { get; init; } = string.Empty;
        public string Sehir { get; init; } = string.Empty;

        /// <summary>"Havalimanı" ya da "Şehir".</summary>
        public string Tur { get; init; } = "Şehir";

        public string Adres { get; init; } = string.Empty;
        public string Telefon { get; init; } = string.Empty;
        public string CalismaSaatleri { get; init; } = string.Empty;
    }
}
