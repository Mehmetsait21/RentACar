using System.Net.Mail;

namespace RentACar.Entities
{
    /// <summary>Araç kiralayan müşteri.</summary>
    public class Musteri : BaseEntity
    {
        private string _tcKimlikNo = string.Empty;
        private string _ad = string.Empty;
        private string _soyad = string.Empty;
        private string _telefon = string.Empty;
        private string? _eposta;
        private string _ehliyetNo = string.Empty;
        private DateTime _ehliyetTarihi;
        private DateTime? _dogumTarihi;

        /// <summary>11 haneli, sadece rakam, 0 ile başlayamaz. Benzersizdir.</summary>
        public string TCKimlikNo
        {
            get => _tcKimlikNo;
            set
            {
                string tc = BosOlamaz(value, "TC Kimlik No");
                if (tc.Length != 11 || !tc.All(char.IsDigit))
                    throw new ArgumentException("TC Kimlik No 11 haneli ve sadece rakamlardan oluşmalıdır.");
                if (tc[0] == '0')
                    throw new ArgumentException("TC Kimlik No 0 ile başlayamaz.");
                _tcKimlikNo = tc;
            }
        }

        public string Ad
        {
            get => _ad;
            set => _ad = BosOlamaz(value, "Ad");
        }

        public string Soyad
        {
            get => _soyad;
            set => _soyad = BosOlamaz(value, "Soyad");
        }

        public string Telefon
        {
            get => _telefon;
            set
            {
                string tel = BosOlamaz(value, "Telefon");
                // Boşluk ve tireleri atıp sadece rakamları kontrol et: "0532 123 45 67"
                string rakamlar = new string(tel.Where(char.IsDigit).ToArray());
                if (rakamlar.Length < 10 || rakamlar.Length > 11)
                    throw new ArgumentException("Telefon numarası 10 veya 11 haneli olmalıdır.");
                _telefon = tel;
            }
        }

        /// <summary>E-posta isteğe bağlıdır; girilirse geçerli formatta olmalıdır.</summary>
        public string? Eposta
        {
            get => _eposta;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    _eposta = null;
                    return;
                }
                // MailAddress geçersiz formatta FormatException fırlatır
                try
                {
                    _eposta = new MailAddress(value.Trim()).Address;
                }
                catch (FormatException)
                {
                    throw new ArgumentException("E-posta adresi geçerli formatta değil.");
                }
            }
        }

        public string EhliyetNo
        {
            get => _ehliyetNo;
            set => _ehliyetNo = BosOlamaz(value, "Ehliyet No");
        }

        public DateTime EhliyetTarihi
        {
            get => _ehliyetTarihi;
            set
            {
                if (value.Date > DateTime.Today)
                    throw new ArgumentException("Ehliyet tarihi gelecekte olamaz.");
                _ehliyetTarihi = value;
            }
        }

        /// <summary>Doğum tarihi (yaş kuralı için). Eski kayıtlarda boş olabilir; kiralamadan önce tamamlatılır.</summary>
        public DateTime? DogumTarihi
        {
            get => _dogumTarihi;
            set
            {
                if (value.HasValue && value.Value.Date >= DateTime.Today.AddYears(-18))
                    throw new ArgumentException("Doğum tarihi en az 18 yaşında olmayı göstermelidir.");
                if (value.HasValue && value.Value.Year < 1920)
                    throw new ArgumentException("Doğum tarihi geçerli değil.");
                _dogumTarihi = value;
            }
        }

        /// <summary>Verilen günde yaş (doğum tarihi yoksa null).</summary>
        public int? YasHesapla(DateTime gun)
        {
            if (_dogumTarihi is not DateTime d) return null;
            int yas = gun.Year - d.Year;
            if (d.Date > gun.Date.AddYears(-yas)) yas--;
            return yas;
        }

        /// <summary>Ehliyet kaç yıllık (EhliyetTarihi = ehliyet alış tarihi).</summary>
        public int EhliyetYiliHesapla(DateTime gun)
        {
            int yil = gun.Year - _ehliyetTarihi.Year;
            if (_ehliyetTarihi.Date > gun.Date.AddYears(-yil)) yil--;
            return yil;
        }

        // Hesaplanan property: veritabanına kaydedilmez (DbContext'te Ignore edildi)
        public string AdSoyad => $"{Ad} {Soyad}";

        // Müşterinin kiralama geçmişi
        public List<Kiralama> Kiralamalar { get; set; } = new List<Kiralama>();

        public override string ToString() => AdSoyad;
    }
}
