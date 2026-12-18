using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Giriş, müşteri kaydı, ilk yönetici hesabı ve çıkış işlemleri.
    /// Parolalar ParolaGuvenligi ile özetlenir; düz metin parola hiçbir yerde saklanmaz.
    /// </summary>
    public class OturumServisi : ServisBase
    {
        private const string HataliGirisMesaji = "Kullanıcı adı veya parola hatalı.";

        // Kullanıcı bulunamasa da parola doğrulaması yapılır; böylece cevap süresinden hangi hesapların var olduğu anlaşılmaz
        private static readonly Lazy<(string Hash, string Tuz)> SahteParola = new(() => ParolaGuvenligi.Uret(Guid.NewGuid().ToString()));

        private readonly IRepository<Kullanici> _kullaniciRepo;
        private readonly IRepository<Musteri> _musteriRepo;

        public OturumServisi()
        {
            _kullaniciRepo = new Repository<Kullanici>(_context);
            _musteriRepo = new Repository<Musteri>(_context);
        }

        /// <summary>Henüz kimse giriş yapmamışken kullanılan oturum.</summary>
        public IOturum MisafirOturumuAc() => new MisafirOturumu();

        /// <summary>Çıkış yapınca oturum tekrar misafire döner.</summary>
        public IOturum CikisYap() => new MisafirOturumu();

        /// <summary>Veritabanında en az bir yönetici hesabı var mı? (yoksa ilk kurulum ekranı açılır)</summary>
        public bool YoneticiVarMi() => _kullaniciRepo.Find(k => k.Rol == KullaniciRolu.Yonetici).Any();

        /// <summary>İlk yönetici hesabını oluşturur. Zaten bir yönetici varsa güvenlik için reddeder.</summary>
        public IOturum IlkYoneticiOlustur(string kullaniciAdi, string parola, string parolaTekrar)
        {
            if (YoneticiVarMi())
                throw new IsKuraliException("Yönetici hesabı zaten oluşturulmuş.");

            ParolaKurallariniKontrolEt(parola, parolaTekrar);
            KullaniciAdiBenzersizMi(kullaniciAdi);

            var (hash, tuz) = ParolaGuvenligi.Uret(parola);
            var kullanici = new Kullanici   // property set blokları adı doğrular (boş / çok kısa olamaz)
            {
                KullaniciAdi = kullaniciAdi,
                ParolaHash = hash,
                ParolaTuzu = tuz,
                Rol = KullaniciRolu.Yonetici
            };
            _kullaniciRepo.Add(kullanici);
            return new YoneticiOturumu(kullanici.KullaniciAdi);
        }

        /// <summary>
        /// Müşterinin parolasını değiştirir: önce eski parola doğrulanır, sonra yeni parola kuralları
        /// (en az 8 karakter, tekrar aynı) kontrol edilip yeni tuzla özetlenir. Düz metin parola saklanmaz.
        /// </summary>
        public void ParolaDegistir(int musteriId, string? eskiParola, string? yeniParola, string? yeniParolaTekrar)
        {
            if (string.IsNullOrEmpty(eskiParola))
                throw new IsKuraliException("Lütfen eski parolanızı girin.");

            Kullanici kullanici = _kullaniciRepo.Find(k => k.MusteriId == musteriId).FirstOrDefault()
                ?? throw new IsKuraliException("Hesabınız bulunamadı.");

            if (!ParolaGuvenligi.Dogrula(eskiParola, kullanici.ParolaHash, kullanici.ParolaTuzu))
                throw new IsKuraliException("Eski parola hatalı.");

            ParolaKurallariniKontrolEt(yeniParola, yeniParolaTekrar);
            if (yeniParola == eskiParola)
                throw new IsKuraliException("Yeni parola eski parolayla aynı olamaz.");

            var (hash, tuz) = ParolaGuvenligi.Uret(yeniParola!);
            kullanici.ParolaHash = hash;
            kullanici.ParolaTuzu = tuz;
            _kullaniciRepo.Update(kullanici);
        }

        /// <summary>
        /// Giriş yapar. beklenenRol, giriş ekranındaki sekmeye göredir (Müşteri / Yönetici):
        /// yönetici parolasıyla "Müşteri" sekmesinden girilemez. Hata mesajı hesabın var olup olmadığını belli etmez.
        /// </summary>
        public IOturum GirisYap(string? kullaniciAdi, string? parola, KullaniciRolu beklenenRol)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(parola))
                throw new IsKuraliException("Kullanıcı adı ve parola boş bırakılamaz.");

            string ad = kullaniciAdi.Trim().ToLowerInvariant();
            Kullanici? kullanici = _kullaniciRepo.Find(k => k.KullaniciAdi == ad, k => k.Musteri!).FirstOrDefault();

            bool parolaDogru;
            if (kullanici != null)
                parolaDogru = ParolaGuvenligi.Dogrula(parola, kullanici.ParolaHash, kullanici.ParolaTuzu);
            else
            {
                ParolaGuvenligi.Dogrula(parola, SahteParola.Value.Hash, SahteParola.Value.Tuz);   // sonuç önemsiz, sadece süre eşitlenir
                parolaDogru = false;
            }

            if (kullanici == null || !parolaDogru || kullanici.Rol != beklenenRol)
                throw new IsKuraliException(HataliGirisMesaji);

            if (kullanici.Rol == KullaniciRolu.Yonetici)
                return new YoneticiOturumu(kullanici.KullaniciAdi);

            Musteri musteri = kullanici.Musteri
                ?? throw new IsKuraliException("Hesabınıza bağlı müşteri kaydı bulunamadı. Lütfen yönetici ile iletişime geçin.");
            return new MusteriOturumu(musteri.AdSoyad, musteri.Id);
        }

        /// <summary>
        /// Müşteri kaydı: Musteri ve Kullanici kayıtlarını BİRLİKTE (transaction ile) oluşturur.
        /// İkisinden biri başarısız olursa hiçbiri kaydedilmez. Hesap adı e-postadır.
        /// </summary>
        public IOturum MusteriKaydet(Musteri musteri, string parola, string parolaTekrar)
        {
            if (string.IsNullOrWhiteSpace(musteri.Eposta))
                throw new IsKuraliException("Hesap oluşturmak için e-posta adresi gereklidir.");

            ParolaKurallariniKontrolEt(parola, parolaTekrar);
            KullaniciAdiBenzersizMi(musteri.Eposta);

            if (_musteriRepo.Find(m => m.TCKimlikNo == musteri.TCKimlikNo).Any())
                throw new IsKuraliException("Bu TC Kimlik No ile kayıtlı bir müşteri zaten var.");

            var (hash, tuz) = ParolaGuvenligi.Uret(parola);
            var kullanici = new Kullanici
            {
                KullaniciAdi = musteri.Eposta,
                ParolaHash = hash,
                ParolaTuzu = tuz,
                Rol = KullaniciRolu.Musteri
            };

            using var islem = _context.Database.BeginTransaction();
            try
            {
                _musteriRepo.Add(musteri);          // önce müşteri kaydedilir (Id oluşur)
                kullanici.MusteriId = musteri.Id;
                _kullaniciRepo.Add(kullanici);      // sonra ona bağlı hesap
                islem.Commit();
            }
            catch
            {
                // Hata olursa ikisi de geri alınır; izlenen nesneler bağlamdan çıkarılır
                islem.Rollback();
                _context.Entry(kullanici).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                _context.Entry(musteri).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                throw;
            }

            return new MusteriOturumu(musteri.AdSoyad, musteri.Id);
        }

        private static void ParolaKurallariniKontrolEt(string? parola, string? parolaTekrar)
        {
            ParolaGuvenligi.KuraliKontrolEt(parola);
            if (parola != parolaTekrar)
                throw new IsKuraliException("Parolalar birbiriyle aynı değil.");
        }

        private void KullaniciAdiBenzersizMi(string kullaniciAdi)
        {
            string ad = (kullaniciAdi ?? string.Empty).Trim().ToLowerInvariant();
            if (_kullaniciRepo.Find(k => k.KullaniciAdi == ad).Any())
                throw new IsKuraliException("Bu kullanıcı adı / e-posta ile zaten bir hesap var.");
        }
    }
}
