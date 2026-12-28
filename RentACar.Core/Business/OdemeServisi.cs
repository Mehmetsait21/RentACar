using RentACar.Business.Odemeler;
using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Kiralama ödemeleri ve borç hesabı.</summary>
    public class OdemeServisi : ServisBase
    {
        private readonly IRepository<Odeme> _odemeRepo;
        private readonly IRepository<Kiralama> _kiralamaRepo;

        public OdemeServisi() : this(PaylasilanBaglam)
        {
        }

        /// <summary>Verilen bağlamla çalışır (ör. test).</summary>
        public OdemeServisi(RentACarDbContext context) : base(context)
        {
            _odemeRepo = new Repository<Odeme>(_context);
            _kiralamaRepo = new Repository<Kiralama>(_context);
        }

        /// <summary>Bir kiralamaya yapılmış ödemeler, tarih sırasıyla.</summary>
        public List<Odeme> Listele(int kiralamaId)
        {
            return _odemeRepo.Find(o => o.KiralamaId == kiralamaId)
                .OrderBy(o => o.OdemeTarihi)
                .ToList();
        }

        /// <summary>Kiralamaya şimdiye kadar ödenen toplam tutar.</summary>
        public decimal OdenenToplam(int kiralamaId)
        {
            // Not: SQLite decimal toplamayı veritabanında yapamaz; liste belleğe alınıp
            // LINQ Sum ile toplanır (Find zaten List<T> döndürür)
            return _odemeRepo.Find(o => o.KiralamaId == kiralamaId).Sum(o => o.Tutar);
        }

        /// <summary>
        /// Kalan borç = toplam ücret - ödenenler.
        /// İptal edilmiş kiralamanın borcu yoktur.
        /// </summary>
        public decimal KalanBorcHesapla(int kiralamaId)
        {
            Kiralama kiralama = KayitGetir(_kiralamaRepo, kiralamaId, "Kiralama");

            if (kiralama.Durum == KiralamaDurumu.Iptal)
                return 0;

            decimal kalan = kiralama.ToplamUcret - OdenenToplam(kiralamaId);
            return Math.Max(0, kalan);
        }

        /// <summary>
        /// Önce kuralları denetler, sonra tutarı seçilen yöntemle tahsil eder, en son kaydeder.
        /// Tahsilat başarısızsa (ör. kart reddi) hata fırlatılır ve kayıt oluşmaz.
        /// </summary>
        public Odeme OdemeEkle(int kiralamaId, decimal tutar, IOdemeYontemi yontem)
        {
            Kiralama kiralama = KayitGetir(_kiralamaRepo, kiralamaId, "Kiralama");

            if (kiralama.Durum == KiralamaDurumu.Iptal)
                throw new IsKuraliException("İptal edilmiş kiralamaya ödeme eklenemez.");

            if (tutar <= 0)
                throw new IsKuraliException("Ödeme tutarı 0'dan büyük olmalıdır.");

            // Kural: kalan borçtan fazla ödeme alınmaz
            decimal kalanBorc = KalanBorcHesapla(kiralamaId);
            if (kalanBorc == 0)
                throw new IsKuraliException("Bu kiralamanın ödenecek borcu kalmadı.");
            if (tutar > kalanBorc)
                throw new IsKuraliException(
                    $"Ödeme tutarı kalan borçtan ({kalanBorc:N2} TL) fazla olamaz.");

            yontem.TahsilEt(tutar);   // nakit, havale ya da kart: hangisi olduğunu bu metot bilmez

            var odeme = new Odeme
            {
                KiralamaId = kiralamaId,
                Tutar = tutar,
                OdemeTipi = yontem.Tip,
                OdemeTarihi = DateTime.Now
            };

            _odemeRepo.Add(odeme);
            return odeme;
        }
    }
}
