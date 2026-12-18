namespace RentACar.Entities
{
    /// <summary>Bir kiralama sırasında oluşan hasar / kaza / hırsızlık kaydı.</summary>
    public class HasarKaydi : BaseEntity
    {
        private decimal _tahminiTutar;
        private decimal _musteriPayi;
        private decimal _sigortaPayi;

        public int KiralamaId { get; set; }
        public Kiralama Kiralama { get; set; } = null!;

        public DateTime Tarih { get; set; } = DateTime.Today;
        public HasarTuru Tur { get; set; } = HasarTuru.Hasar;

        /// <summary>Hasarlı parçalar (ör. "Ön tampon, sol far").</summary>
        public string HasarliParcalar { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;

        public decimal TahminiTutar
        {
            get => _tahminiTutar;
            set => _tahminiTutar = Negatif(value, "Tahmini tutar");
        }

        /// <summary>Muafiyet gereği müşterinin ödeyeceği pay.</summary>
        public decimal MusteriPayi
        {
            get => _musteriPayi;
            set => _musteriPayi = Negatif(value, "Müşteri payı");
        }

        public decimal SigortaPayi
        {
            get => _sigortaPayi;
            set => _sigortaPayi = Negatif(value, "Sigorta payı");
        }

        /// <summary>Kaza tutanağı düzenlendi mi?</summary>
        public bool TutanakVar { get; set; }

        public HasarDurumu Durum { get; set; } = HasarDurumu.Bildirildi;

        private static decimal Negatif(decimal deger, string alan)
        {
            if (deger < 0) throw new ArgumentException($"{alan} negatif olamaz.");
            return deger;
        }
    }
}
