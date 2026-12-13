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
        int AktifKiralama,
        int BugunTeslimEdilecek,
        decimal ToplamTahsilat);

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
            decimal tahsilat = _odemeRepo.GetAll().Sum(o => o.Tutar);

            return new AnaSayfaOzeti(
                ToplamArac: araclar.Count,
                MusaitArac: araclar.Count(a => a.Durum == AracDurumu.Musait),
                KiradaArac: araclar.Count(a => a.Durum == AracDurumu.Kirada),
                BakimdaArac: araclar.Count(a => a.Durum == AracDurumu.Bakimda),
                AktifKiralama: aktifler.Count,
                BugunTeslimEdilecek: bugunTeslim,
                ToplamTahsilat: tahsilat);
        }
    }
}
