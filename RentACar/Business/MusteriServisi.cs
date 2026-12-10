using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Müşteri işlemleri ve müşteriyle ilgili iş kuralları.</summary>
    public class MusteriServisi : ServisBase
    {
        private readonly IRepository<Musteri> _musteriRepo;
        private readonly IRepository<Kiralama> _kiralamaRepo;

        public MusteriServisi()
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

            // LINQ ile müşterinin kiralamaları
            List<Kiralama> kiralamalar = _kiralamaRepo.Find(k => k.MusteriId == id);

            if (kiralamalar.Any(k => k.Durum == KiralamaDurumu.Aktif))
                throw new IsKuraliException("Aktif kiralaması olan müşteri silinemez.");

            if (kiralamalar.Count > 0)
                throw new IsKuraliException("Bu müşterinin kiralama geçmişi olduğu için silinemez.");

            _musteriRepo.Delete(id);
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
