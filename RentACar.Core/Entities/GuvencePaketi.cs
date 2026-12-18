namespace RentACar.Entities
{
    /// <summary>
    /// Sigorta / güvence paketi (Temel, Standart, Tam). Fiyat ve muafiyet "standart" kategori içindir;
    /// Lüks kategoride ikisi de 2 katıdır (kural aşağıdaki metotlardadır).
    /// </summary>
    public class GuvencePaketi : BaseEntity
    {
        private string _ad = string.Empty;
        private decimal _gunlukUcret;
        private decimal _muafiyetTutari;

        /// <summary>Lüks kategoride güvence ücreti ve muafiyet bu çarpanla büyür.</summary>
        public const decimal LuksCarpani = 2m;

        public string Ad
        {
            get => _ad;
            set => _ad = BosOlamaz(value, "Güvence paketi adı");
        }

        public string Aciklama { get; set; } = string.Empty;

        /// <summary>Günlük ek ücret (0 = fiyata dahil).</summary>
        public decimal GunlukUcret
        {
            get => _gunlukUcret;
            set
            {
                if (value < 0) throw new ArgumentException("Güvence ücreti negatif olamaz.");
                _gunlukUcret = value;
            }
        }

        /// <summary>Kazada müşterinin ödeyeceği en yüksek tutar.</summary>
        public decimal MuafiyetTutari
        {
            get => _muafiyetTutari;
            set
            {
                if (value < 0) throw new ArgumentException("Muafiyet tutarı negatif olamaz.");
                _muafiyetTutari = value;
            }
        }

        /// <summary>Kapsam maddeleri; noktalı virgülle ayrılmış metin (ör. "Zorunlu trafik;Kasko").</summary>
        public string Kapsamlar { get; set; } = string.Empty;

        /// <summary>Ekranda görünme sırası.</summary>
        public int Sira { get; set; }

        public IEnumerable<string> KapsamListesi =>
            Kapsamlar.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static decimal Carpan(string? kategoriAdi) =>
            string.Equals(kategoriAdi?.Trim(), "Lüks", StringComparison.OrdinalIgnoreCase) ? LuksCarpani : 1m;

        /// <summary>Kategoriye göre günlük güvence ücreti (Lüks: 2 katı).</summary>
        public decimal GunlukUcretHesapla(string? kategoriAdi) => GunlukUcret * Carpan(kategoriAdi);

        /// <summary>Kategoriye göre muafiyet tutarı (Lüks: 2 katı).</summary>
        public decimal MuafiyetHesapla(string? kategoriAdi) => MuafiyetTutari * Carpan(kategoriAdi);

        public override string ToString() => Ad;
    }
}
