namespace RentACar.Entities
{
    /// <summary>Bir kiralama için yapılan ödeme.</summary>
    public class Odeme : BaseEntity
    {
        private decimal _tutar;

        public int KiralamaId { get; set; }
        public Kiralama Kiralama { get; set; } = null!;

        public decimal Tutar
        {
            get => _tutar;
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Ödeme tutarı 0'dan büyük olmalıdır.");
                _tutar = value;
            }
        }

        public DateTime OdemeTarihi { get; set; } = DateTime.Now;

        public OdemeTipi OdemeTipi { get; set; } = OdemeTipi.Nakit;
    }
}
