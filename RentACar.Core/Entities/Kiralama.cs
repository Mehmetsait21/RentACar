namespace RentACar.Entities
{
    /// <summary>Bir müşterinin bir aracı belirli tarihler arasında kiralaması.</summary>
    public class Kiralama : BaseEntity
    {
        private DateTime _baslangicTarihi;
        private DateTime _bitisTarihi;
        private DateTime? _teslimTarihi;
        private decimal _toplamUcret;

        // Yabancı anahtarlar ve ilişkiler
        public int AracId { get; set; }
        public Arac Arac { get; set; } = null!;

        public int MusteriId { get; set; }
        public Musteri Musteri { get; set; } = null!;

        public DateTime BaslangicTarihi
        {
            get => _baslangicTarihi;
            set
            {
                // Bitiş tarihi önceden atanmışsa, başlangıç ondan sonra olamaz
                if (_bitisTarihi != default && value.Date > _bitisTarihi.Date)
                    throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
                _baslangicTarihi = value;
            }
        }

        public DateTime BitisTarihi
        {
            get => _bitisTarihi;
            set
            {
                // Başlangıç tarihi önceden atanmışsa, bitiş ondan önce olamaz
                if (_baslangicTarihi != default && value.Date < _baslangicTarihi.Date)
                    throw new ArgumentException("Bitiş tarihi başlangıç tarihinden önce olamaz.");
                _bitisTarihi = value;
            }
        }

        /// <summary>Araç teslim edilmediyse boştur (null).</summary>
        public DateTime? TeslimTarihi
        {
            get => _teslimTarihi;
            set
            {
                if (value.HasValue && value.Value.Date < _baslangicTarihi.Date)
                    throw new ArgumentException("Teslim tarihi başlangıç tarihinden önce olamaz.");
                _teslimTarihi = value;
            }
        }

        public decimal ToplamUcret
        {
            get => _toplamUcret;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Toplam ücret negatif olamaz.");
                _toplamUcret = value;
            }
        }

        public KiralamaDurumu Durum { get; set; } = KiralamaDurumu.Aktif;

        // ---- Güvence, ek hizmet, rezervasyon ve teslim bilgileri ----
        public int? GuvencePaketiId { get; set; }
        public GuvencePaketi? GuvencePaketi { get; set; }

        /// <summary>TRC-2026-000123 biçiminde benzersiz rezervasyon numarası.</summary>
        public string? RezervasyonNo { get; set; }

        /// <summary>Alış ve iade şubesi (şube Id'si; şubeler subeler.json dosyasındadır).</summary>
        public string? AlisSubesi { get; set; }
        public string? IadeSubesi { get; set; }

        public string? KampanyaKodu { get; set; }

        /// <summary>Kampanya ve uzun dönem gibi indirimlerin toplamı (bilgi amaçlı; ToplamUcret zaten indirimli tutardır).</summary>
        public decimal IndirimTutari { get; set; }

        public int? AlisKm { get; set; }
        public int? IadeKm { get; set; }
        public string? AlisYakit { get; set; }
        public string? IadeYakit { get; set; }

        public List<KiralamaEkHizmet> EkHizmetler { get; set; } = new List<KiralamaEkHizmet>();
        public List<HasarKaydi> HasarKayitlari { get; set; } = new List<HasarKaydi>();

        // Bu kiralamaya yapılan ödemeler (bir kiralamanın birden çok ödemesi olabilir)
        public List<Odeme> Odemeler { get; set; } = new List<Odeme>();

        // Hesaplanan property'ler (tabloya yazılmaz): ödenen tutar ve kalan borç.
        // Ödemeler yüklü olmalıdır (Listele bunları birlikte getirir).
        public decimal OdenenTutar => Odemeler.Sum(o => o.Tutar);

        // İptal edilmiş kiralamanın borcu yoktur; borç hiçbir zaman negatif olmaz
        public decimal KalanBorc => Durum == KiralamaDurumu.Iptal ? 0 : Math.Max(0, ToplamUcret - OdenenTutar);

        // Hesaplanan property: kiralama kaç gün sürüyor (en az 1 gün)
        public int GunSayisi => Math.Max(1, (BitisTarihi.Date - BaslangicTarihi.Date).Days);
    }
}
