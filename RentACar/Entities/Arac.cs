namespace RentACar.Entities
{
    /// <summary>Kiralanabilir araç.</summary>
    public class Arac : BaseEntity
    {
        // Kapsülleme: doğrulama gereken alanlar private tutulur
        private string _plaka = string.Empty;
        private string _marka = string.Empty;
        private string _model = string.Empty;
        private int _yil;
        private decimal _gunlukUcret;
        private int _kilometre;

        /// <summary>Plaka benzersizdir (veritabanında unique index var).</summary>
        public string Plaka
        {
            get => _plaka;
            // Plaka büyük harfe çevrilip saklanır: "34 abc 123" -> "34 ABC 123"
            // ToUpperInvariant: Türkçe ayarda "i" harfinin "İ" olmasını engeller
            set => _plaka = BosOlamaz(value, "Plaka").ToUpperInvariant();
        }

        public string Marka
        {
            get => _marka;
            set => _marka = BosOlamaz(value, "Marka");
        }

        public string Model
        {
            get => _model;
            set => _model = BosOlamaz(value, "Model");
        }

        public int Yil
        {
            get => _yil;
            set
            {
                // Gelecek yılın modeli de kabul edilir
                int enYeni = DateTime.Now.Year + 1;
                if (value < 1990 || value > enYeni)
                    throw new ArgumentException($"Model yılı 1990 ile {enYeni} arasında olmalıdır.");
                _yil = value;
            }
        }

        public YakitTipi YakitTipi { get; set; }

        public VitesTipi VitesTipi { get; set; }

        public decimal GunlukUcret
        {
            get => _gunlukUcret;
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Günlük ücret 0'dan büyük olmalıdır.");
                _gunlukUcret = value;
            }
        }

        public int Kilometre
        {
            get => _kilometre;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Kilometre negatif olamaz.");
                _kilometre = value;
            }
        }

        // Yeni eklenen araç varsayılan olarak müsaittir
        public AracDurumu Durum { get; set; } = AracDurumu.Musait;

        // Yabancı anahtar ve ilişki (her araç bir kategoriye aittir)
        public int KategoriId { get; set; }
        public Kategori Kategori { get; set; } = null!;

        // Aracın kiralama geçmişi
        public List<Kiralama> Kiralamalar { get; set; } = new List<Kiralama>();

        public override string ToString() => $"{Plaka} - {Marka} {Model}";
    }
}
