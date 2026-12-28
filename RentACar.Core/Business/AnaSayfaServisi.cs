using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Ana Sayfa kartlarında gösterilen özet rakamlar.</summary>
    public sealed record AnaSayfaOzeti(
        int ToplamArac,
        int MusaitArac,
        int KiradaArac,
        int BakimdaArac,
        int BelgesiGecmisArac,
        int AktifKiralama,
        int BugunTeslimEdilecek,
        decimal ToplamTahsilat,
        decimal BuAyGelir,
        IReadOnlyList<GunlukGelir> Son30Gun);

    /// <summary>Bir günde alınan ödemelerin toplamı (ödeme yoksa 0).</summary>
    public sealed record GunlukGelir(DateTime Gun, decimal Tutar);

    /// <summary>Ana Sayfa için araç, kiralama ve ödeme istatistiklerini hesaplar.</summary>
    public class AnaSayfaServisi : ServisBase
    {
        private readonly IRepository<Arac> _aracRepo;
        private readonly IRepository<Kiralama> _kiralamaRepo;
        private readonly IRepository<Odeme> _odemeRepo;

        public AnaSayfaServisi() : this(PaylasilanBaglam)
        {
        }

        /// <summary>Verilen bağlamla çalışır (web: her istek kendi bağlamını kullanır).</summary>
        public AnaSayfaServisi(RentACarDbContext context) : base(context)
        {
            _aracRepo = new Repository<Arac>(_context);
            _kiralamaRepo = new Repository<Kiralama>(_context);
            _odemeRepo = new Repository<Odeme>(_context);
        }

        /// <summary>Tüm özet rakamları tek seferde hesaplar.</summary>
        public AnaSayfaOzeti OzetGetir()
        {
            List<Arac> araclar = _aracRepo.GetAll();
            List<Kiralama> aktifler = _kiralamaRepo.Find(k => k.Durum == KiralamaDurumu.Aktif);

            // Bitiş tarihi bugün olan aktif kiralamalar = bugün teslim edilmesi beklenen araçlar
            int bugunTeslim = aktifler.Count(k => k.BitisTarihi.Date == DateTime.Today);

            // Not: SQLite decimal toplamayı veritabanında yapamaz; liste belleğe alınıp LINQ ile toplanır
            List<Odeme> odemeler = _odemeRepo.GetAll();
            decimal tahsilat = odemeler.Sum(o => o.Tutar);

            // Her araç tek bir gruba girer; dört grubun toplamı araç sayısını verir
            var hesap = new MusaitlikHesabi(aktifler, DateTime.Today);
            int musait = araclar.Count(hesap.BugunMusait);
            int kirada = araclar.Count(hesap.KiradaMi);
            int bakimda = araclar.Count(a => a.Durum == AracDurumu.Bakimda);

            return new AnaSayfaOzeti(
                ToplamArac: araclar.Count,
                MusaitArac: musait,
                KiradaArac: kirada,
                BakimdaArac: bakimda,
                BelgesiGecmisArac: araclar.Count - musait - kirada - bakimda,
                AktifKiralama: aktifler.Count,
                BugunTeslimEdilecek: bugunTeslim,
                ToplamTahsilat: tahsilat,
                BuAyGelir: BuAyGeliriHesapla(odemeler, DateTime.Today),
                Son30Gun: GunlukGelirleriHesapla(odemeler, DateTime.Today));
        }

        /// <summary>İçinde bulunulan ayda alınan ödemelerin toplamı. Gelir, ödemenin alındığı güne yazılır.</summary>
        public static decimal BuAyGeliriHesapla(IEnumerable<Odeme> odemeler, DateTime bugun) =>
            odemeler.Where(o => o.OdemeTarihi.Year == bugun.Year && o.OdemeTarihi.Month == bugun.Month).Sum(o => o.Tutar);

        /// <summary>Bugün dahil son 30 günün günlük gelirleri, eskiden yeniye. Ödeme olmayan günler 0 ile listede kalır.</summary>
        public static List<GunlukGelir> GunlukGelirleriHesapla(IEnumerable<Odeme> odemeler, DateTime bugun, int gunSayisi = 30)
        {
            var toplamlar = odemeler.GroupBy(o => o.OdemeTarihi.Date).ToDictionary(g => g.Key, g => g.Sum(o => o.Tutar));
            return Enumerable.Range(0, gunSayisi)
                .Select(i => bugun.Date.AddDays(i - gunSayisi + 1))
                .Select(gun => new GunlukGelir(gun, toplamlar.GetValueOrDefault(gun)))
                .ToList();
        }

    }
}
