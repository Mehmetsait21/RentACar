using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Araç işlemleri ve araçla ilgili iş kuralları.</summary>
    public class AracServisi : ServisBase
    {
        private readonly IRepository<Arac> _aracRepo;
        private readonly IRepository<Kategori> _kategoriRepo;
        private readonly IRepository<Kiralama> _kiralamaRepo;

        public AracServisi() : this(PaylasilanBaglam)
        {
        }

        /// <summary>Verilen bağlamla çalışır (web: her istek kendi bağlamını kullanır).</summary>
        public AracServisi(RentACarDbContext context) : base(context)
        {
            _aracRepo = new Repository<Arac>(_context);
            _kategoriRepo = new Repository<Kategori>(_context);
            _kiralamaRepo = new Repository<Kiralama>(_context);
        }

        /// <summary>Tüm araçlar, kategorileriyle birlikte, plakaya göre sıralı.</summary>
        public List<Arac> Listele()
        {
            return _aracRepo.GetAll(a => a.Kategori)
                .OrderBy(a => a.Plaka)
                .ToList();
        }

        /// <summary>Sadece kiralanabilir (müsait) araçlar.</summary>
        public List<Arac> MusaitAraclariListele()
        {
            return _aracRepo.Find(a => a.Durum == AracDurumu.Musait, a => a.Kategori)
                .OrderBy(a => a.Plaka)
                .ToList();
        }

        public Arac? Getir(int id)
        {
            return _aracRepo.Find(a => a.Id == id, a => a.Kategori).FirstOrDefault();
        }

        public void Ekle(Arac arac)
        {
            // Araç ancak kiralama başlatılarak kiraya çıkar; elle "Kirada" eklenemez
            if (arac.Durum == AracDurumu.Kirada)
                throw new IsKuraliException("Yeni araç 'Kirada' durumunda eklenemez.");

            KategoriVarMi(arac.KategoriId);
            PlakaBenzersizMi(arac);
            _aracRepo.Add(arac);
        }

        public void Guncelle(Arac arac)
        {
            try
            {
                // Kontrol formdaki değere göre değil, veritabanındaki gerçek duruma göre yapılır
                var kayitli = KayitliDegerler(arac, "araç");
                var kayitliDurum = (AracDurumu)kayitli[nameof(Arac.Durum)]!;

                if (kayitliDurum == AracDurumu.Kirada)
                    throw new IsKuraliException("Kiradaki araç güncellenemez. Önce aracı teslim alın.");

                if (arac.Durum == AracDurumu.Kirada)
                    throw new IsKuraliException("Araç durumu elle 'Kirada' yapılamaz. Kiralama başlatın.");

                KategoriVarMi(arac.KategoriId);
                PlakaBenzersizMi(arac);
                _aracRepo.Update(arac);
            }
            catch (IsKuraliException)
            {
                // Kural ihlalinde formda yapılan değişiklikleri geri al, hatayı UI'a ilet
                DegisiklikleriGeriAl(arac);
                throw;
            }
        }

        public void Sil(int id)
        {
            Arac arac = KayitGetir(_aracRepo, id, "Araç");

            if (arac.Durum == AracDurumu.Kirada)
                throw new IsKuraliException("Kiradaki araç silinemez. Önce aracı teslim alın.");

            // Geçmiş kayıtlar bozulmasın diye kiralama geçmişi olan araç silinmez
            if (_kiralamaRepo.Find(k => k.AracId == id).Any())
                throw new IsKuraliException(
                    "Bu aracın kiralama geçmişi olduğu için silinemez. Gerekirse durumunu 'Bakımda' yapın.");

            _aracRepo.Delete(id);
        }

        // Kural: plaka benzersiz olmalı (Plaka setter'ı zaten büyük harfe çeviriyor)
        private void PlakaBenzersizMi(Arac arac)
        {
            bool ayniPlakaVar = _aracRepo.Find(a => a.Plaka == arac.Plaka && a.Id != arac.Id).Any();
            if (ayniPlakaVar)
                throw new IsKuraliException($"'{arac.Plaka}' plakalı bir araç zaten kayıtlı.");
        }

        private void KategoriVarMi(int kategoriId)
        {
            if (_kategoriRepo.GetById(kategoriId) == null)
                throw new IsKuraliException("Lütfen geçerli bir kategori seçin.");
        }
    }
}
