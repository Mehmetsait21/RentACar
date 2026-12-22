using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Kategori işlemleri ve kategoriyle ilgili iş kuralları.</summary>
    public class KategoriServisi : ServisBase
    {
        // Servis, veriye arayüz (IRepository) üzerinden erişir
        private readonly IRepository<Kategori> _kategoriRepo;
        private readonly IRepository<Arac> _aracRepo;

        public KategoriServisi() : this(PaylasilanBaglam) { }

        /// <summary>Verilen bağlamla çalışır (ör. testler).</summary>
        public KategoriServisi(RentACarDbContext context) : base(context)
        {
            _kategoriRepo = new Repository<Kategori>(_context);
            _aracRepo = new Repository<Arac>(_context);
        }

        /// <summary>Tüm kategoriler, ada göre sıralı.</summary>
        public List<Kategori> Listele()
        {
            return _kategoriRepo.GetAll()
                .OrderBy(k => k.Ad)
                .ToList();
        }

        /// <summary>Her kategori için araç sayısını da içeren özet liste (kategori listesi ekranı için).</summary>
        public List<KategoriOzeti> OzetListele()
        {
            // Araçlar ilişkisiyle birlikte çekilir, LINQ ile sayıya dönüştürülür
            return _kategoriRepo.GetAll(k => k.Araclar)
                .OrderBy(k => k.Ad)
                .Select(k => new KategoriOzeti { Id = k.Id, Ad = k.Ad, AracSayisi = k.Araclar.Count })
                .ToList();
        }

        public Kategori? Getir(int id)
        {
            return _kategoriRepo.GetById(id);
        }

        public void Ekle(Kategori kategori)
        {
            AdBenzersizMi(kategori);
            _kategoriRepo.Add(kategori);
        }

        public void Guncelle(Kategori kategori)
        {
            try
            {
                KayitliDegerler(kategori, "kategori");   // kayıt var mı kontrolü
                AdBenzersizMi(kategori);
                _kategoriRepo.Update(kategori);
            }
            catch (IsKuraliException)
            {
                // Kural ihlalinde formda yapılan değişiklikleri geri al, hatayı UI'a ilet
                DegisiklikleriGeriAl(kategori);
                throw;
            }
        }

        public void Sil(int id)
        {
            KayitGetir(_kategoriRepo, id, "Kategori");

            // LINQ: bu kategoriye bağlı araç var mı?
            int aracSayisi = _aracRepo.Find(a => a.KategoriId == id).Count;
            if (aracSayisi > 0)
                throw new IsKuraliException(
                    $"Bu kategoriye ait {aracSayisi} araç var. Önce araçları başka kategoriye taşıyın veya silin.");

            _kategoriRepo.Delete(id);
        }

        // Kural: aynı adda iki kategori olamaz (büyük/küçük harf farkı önemsiz)
        private void AdBenzersizMi(Kategori kategori)
        {
            bool ayniAdVar = _kategoriRepo.GetAll()
                .Any(k => k.Id != kategori.Id &&
                          string.Equals(k.Ad, kategori.Ad, StringComparison.CurrentCultureIgnoreCase));

            if (ayniAdVar)
                throw new IsKuraliException($"'{kategori.Ad}' adında bir kategori zaten var.");
        }
    }
}
