namespace RentACar.Entities
{
    /// <summary>
    /// Uygulamaya giriş yapabilen hesap. Parola ASLA düz metin saklanmaz:
    /// sadece tuzlanmış PBKDF2 özeti (ParolaHash) ve o hesaba özel rastgele tuz (ParolaTuzu) tutulur.
    /// </summary>
    public class Kullanici : BaseEntity
    {
        private string _kullaniciAdi = string.Empty;
        private string _parolaHash = string.Empty;
        private string _parolaTuzu = string.Empty;

        /// <summary>Yönetici için kullanıcı adı, müşteri için e-posta. Küçük harfe çevrilip saklanır; benzersizdir.</summary>
        public string KullaniciAdi
        {
            get => _kullaniciAdi;
            set
            {
                // ToLowerInvariant: Türkçe ayarda "I" harfinin "ı" olmasını engeller, kayıt/giriş aynı kuralı kullanır
                string ad = BosOlamaz(value, "Kullanıcı adı / e-posta").ToLowerInvariant();
                if (ad.Length < 3)
                    throw new ArgumentException("Kullanıcı adı en az 3 karakter olmalıdır.");
                if (ad.Length > 100)
                    throw new ArgumentException("Kullanıcı adı en fazla 100 karakter olabilir.");
                _kullaniciAdi = ad;
            }
        }

        /// <summary>Parolanın PBKDF2 özeti (Base64). Parolanın kendisi hiçbir yerde saklanmaz.</summary>
        public string ParolaHash
        {
            get => _parolaHash;
            set => _parolaHash = BosOlamaz(value, "Parola özeti");
        }

        /// <summary>Her hesap için ayrı üretilen rastgele tuz (Base64).</summary>
        public string ParolaTuzu
        {
            get => _parolaTuzu;
            set => _parolaTuzu = BosOlamaz(value, "Parola tuzu");
        }

        public KullaniciRolu Rol { get; set; } = KullaniciRolu.Musteri;

        /// <summary>Müşteri hesabıysa bağlı olduğu müşteri kaydı; yönetici hesabında boştur (null).</summary>
        public int? MusteriId { get; set; }
        public Musteri? Musteri { get; set; }
    }
}
