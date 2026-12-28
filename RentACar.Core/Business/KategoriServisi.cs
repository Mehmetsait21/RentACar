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
        private readonly IRepository<Kiralama> _kiralamaRepo;

        public KategoriServisi() : this(PaylasilanBaglam) { }

        /// <summary>Verilen bağlamla çalışır (ör. testler).</summary>
        public KategoriServisi(RentACarDbContext context) : base(context)
        {
            _kategoriRepo = new Repository<Kategori>(_context);
            _aracRepo = new Repository<Arac>(_context);
            _kiralamaRepo = new Repository<Kiralama>(_context);
        }

        /// <summary>Tüm kategoriler, ada göre sıralı.</summary>
        public List<Kategori> Listele()
        {
            return _kategoriRepo.GetAll()
                .OrderBy(k => k.Ad)
                .ToList();
        }

        /// <summary>Kategoriler sayfasındaki kartlar: ortak kategori sırasıyla, araçlarından hesaplanan özetler.</summary>
        public List<KategoriOzeti> OzetListele()
        {
            var musaitlik = new MusaitlikHesabi(_kiralamaRepo.Find(k => k.Durum == KiralamaDurumu.Aktif), DateTime.Today);
            return _kategoriRepo.GetAll(k => k.Araclar)
                .OrderBy(k => KategoriOzeti.Sira(k.Ad)).ThenBy(k => k.Ad)
                .Select(k => new KategoriOzeti(k, musaitlik))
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
            if (KategoriOzeti.SilmeEngeliMetni(aracSayisi) is string neden)
                throw new IsKuraliException(neden);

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
