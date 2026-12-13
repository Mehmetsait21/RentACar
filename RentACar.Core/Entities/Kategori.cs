namespace RentACar.Entities
{
    /// <summary>Araç kategorisi (Ekonomik, SUV, Lüks vb.).</summary>
    public class Kategori : BaseEntity
    {
        // Kapsülleme: değer private alanda tutulur, dışarıya property ile açılır
        private string _ad = string.Empty;

        public string Ad
        {
            get => _ad;
            set
            {
                string temiz = BosOlamaz(value, "Kategori adı");
                if (temiz.Length > 50)
                    throw new ArgumentException("Kategori adı en fazla 50 karakter olabilir.");
                _ad = temiz;
            }
        }

        // Bu kategoriye ait araçlar (bire-çok ilişki)
        public List<Arac> Araclar { get; set; } = new List<Arac>();

        public override string ToString() => Ad;
    }
}
