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

        // Poliçe ve muayene bitiş tarihleri (boşsa kayıt girilmemiştir). Süresi geçmiş araç kiralanamaz.
        public DateTime? TrafikSigortasiBitis { get; set; }
        public DateTime? KaskoBitis { get; set; }
        public DateTime? MuayeneBitis { get; set; }

        // Yeni eklenen araç varsayılan olarak müsaittir
        public AracDurumu Durum { get; set; } = AracDurumu.Musait;

        // Yabancı anahtar ve ilişki (her araç bir kategoriye aittir)
        public int KategoriId { get; set; }
        public Kategori Kategori { get; set; } = null!;

        /// <summary>Poliçe uyarısı için kaç gün kala "yaklaşıyor" denir.</summary>
        public const int PoliceUyariGunu = 30;

        /// <summary>Süresi dolmuş belgelerin adları (boşsa araç kiralanabilir). Tarihi girilmemiş belge sayılmaz.</summary>
        public List<string> SuresiGecenBelgeler(DateTime bugun)
        {
            var liste = new List<string>();
            if (TrafikSigortasiBitis is DateTime t && t.Date < bugun.Date) liste.Add("Trafik sigortası");
            if (KaskoBitis is DateTime k && k.Date < bugun.Date) liste.Add("Kasko");
            if (MuayeneBitis is DateTime m && m.Date < bugun.Date) liste.Add("Muayene");
            return liste;
        }

        /// <summary>Genel poliçe durumu: süresi dolmuş > 30 gün içinde bitecek > geçerli.</summary>
        public PoliceDurumu PoliceDurumuHesapla(DateTime bugun)
        {
            if (SuresiGecenBelgeler(bugun).Count > 0) return PoliceDurumu.SuresiDoldu;
            var tarihler = new[] { TrafikSigortasiBitis, KaskoBitis, MuayeneBitis };
            return tarihler.Any(d => d is DateTime x && x.Date <= bugun.Date.AddDays(PoliceUyariGunu))
                ? PoliceDurumu.Yaklasiyor : PoliceDurumu.Gecerli;
        }

        // Aracın kiralama geçmişi
        public List<Kiralama> Kiralamalar { get; set; } = new List<Kiralama>();

        public override string ToString() => $"{Plaka} - {Marka} {Model}";
    }
}
