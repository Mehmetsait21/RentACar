namespace RentACar.Entities
{
    /// <summary>Günlük ücretli ek hizmet (ek sürücü, çocuk koltuğu, navigasyon, kar zinciri).</summary>
    public class EkHizmet : BaseEntity
    {
        private string _ad = string.Empty;
        private decimal _gunlukUcret;

        public string Ad
        {
            get => _ad;
            set => _ad = BosOlamaz(value, "Ek hizmet adı");
        }

        public string Aciklama { get; set; } = string.Empty;

        public decimal GunlukUcret
        {
            get => _gunlukUcret;
            set
            {
                if (value < 0) throw new ArgumentException("Ek hizmet ücreti negatif olamaz.");
                _gunlukUcret = value;
            }
        }

        public List<KiralamaEkHizmet> Kiralamalar { get; set; } = new();

        public override string ToString() => Ad;
    }

    /// <summary>
    /// Kiralama ile EkHizmet arasındaki çoka-çok ilişkinin ara tablosu.
    /// Bir kiralamada birden çok ek hizmet olabilir; bir ek hizmet birçok kiralamada kullanılabilir.
    /// Kiralama anındaki günlük ücret burada saklanır (ek hizmet fiyatı sonradan değişse de eski kiralama etkilenmez).
    /// </summary>
    public class KiralamaEkHizmet : BaseEntity
    {
        public int KiralamaId { get; set; }
        public Kiralama Kiralama { get; set; } = null!;

        public int EkHizmetId { get; set; }
        public EkHizmet EkHizmet { get; set; } = null!;

        /// <summary>Kiralama anındaki günlük ücret.</summary>
        public decimal GunlukUcret { get; set; }
    }
}
