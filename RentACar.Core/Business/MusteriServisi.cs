using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Müşteri işlemleri ve müşteriyle ilgili iş kuralları.</summary>
    public class MusteriServisi : ServisBase
    {
        private readonly IRepository<Musteri> _musteriRepo;
        private readonly IRepository<Kiralama> _kiralamaRepo;

        public MusteriServisi() : this(PaylasilanBaglam) { }

        /// <summary>Verilen bağlamla çalışır (ör. testler).</summary>
        public MusteriServisi(RentACarDbContext context) : base(context)
        {
            _musteriRepo = new Repository<Musteri>(_context);
            _kiralamaRepo = new Repository<Kiralama>(_context);
        }

        /// <summary>Tüm müşteriler, ad-soyada göre sıralı.</summary>
        public List<Musteri> Listele()
        {
            return _musteriRepo.GetAll()
                .OrderBy(m => m.Ad)
                .ThenBy(m => m.Soyad)
                .ToList();
        }

        /// <summary>Tüm müşteriler, kiralama sayısı ve harcama özetiyle (ada göre sıralı).</summary>
        public List<MusteriOzeti> OzetListele()
        {
            // Ödemeler de yüklenir: kalan borç bunlardan hesaplanır
            var kiralamalar = _kiralamaRepo.GetAll(k => k.Odemeler).ToLookup(k => k.MusteriId);
            return Listele().Select(m => new MusteriOzeti(m, kiralamalar[m.Id])).ToList();
        }

        /// <summary>Tek müşterinin özeti (Profilim sayfası ve müşteri detayı).</summary>
        public MusteriOzeti OzetGetir(int id)
        {
            Musteri musteri = KayitGetir(_musteriRepo, id, "Müşteri");
            return new MusteriOzeti(musteri, _kiralamaRepo.Find(k => k.MusteriId == id, k => k.Odemeler));
        }

        public Musteri? Getir(int id)
        {
            return _musteriRepo.GetById(id);
        }

        public void Ekle(Musteri musteri)
        {
            TcBenzersizMi(musteri);
            _musteriRepo.Add(musteri);
        }

        public void Guncelle(Musteri musteri)
        {
            try
            {
                KayitliDegerler(musteri, "müşteri");   // kayıt var mı kontrolü
                TcBenzersizMi(musteri);
                _musteriRepo.Update(musteri);
            }
            catch (IsKuraliException)
            {
                // Kural ihlalinde formda yapılan değişiklikleri geri al, hatayı UI'a ilet
                DegisiklikleriGeriAl(musteri);
                throw;
            }
        }

        public void Sil(int id)
        {
            KayitGetir(_musteriRepo, id, "Müşteri");
            if (SilmeEngeli(id) is string neden) throw new IsKuraliException(neden);
            _musteriRepo.Delete(id);
        }

        /// <summary>
        /// Müşteri silinemiyorsa nedenini, silinebiliyorsa null döndürür. Hem Sil işlemi hem de ekrandaki pasif düğmenin
        /// ipucu bu metodu kullanır; kural tek yerdedir.
        /// </summary>
        public string? SilmeEngeli(int id)
        {
            // LINQ ile müşterinin kiralamaları
            List<Kiralama> kiralamalar = _kiralamaRepo.Find(k => k.MusteriId == id);

            if (kiralamalar.Any(k => k.Durum == KiralamaDurumu.Aktif))
                return "Aktif kiralaması olan müşteri silinemez.";
            if (kiralamalar.Count > 0)
                return "Bu müşterinin kiralama geçmişi olduğu için silinemez.";
            if (_context.Set<Kullanici>().Any(k => k.MusteriId == id))
                return "Bu müşterinin giriş hesabı olduğu için silinemez.";
            return null;
        }

        // Kural: aynı TC Kimlik No ile iki müşteri olamaz
        private void TcBenzersizMi(Musteri musteri)
        {
            bool ayniTcVar = _musteriRepo
                .Find(m => m.TCKimlikNo == musteri.TCKimlikNo && m.Id != musteri.Id)
                .Any();

            if (ayniTcVar)
                throw new IsKuraliException($"{musteri.TCKimlikNo} TC Kimlik No ile kayıtlı bir müşteri zaten var.");
        }
    }
}
