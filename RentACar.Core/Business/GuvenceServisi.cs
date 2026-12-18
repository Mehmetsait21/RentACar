using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Güvence paketlerini ve ek hizmetleri listeler (kiralama sihirbazı bunları gösterir).</summary>
    public class GuvenceServisi : ServisBase
    {
        private readonly IRepository<GuvencePaketi> _paketRepo;
        private readonly IRepository<EkHizmet> _ekHizmetRepo;

        public GuvenceServisi() : this(PaylasilanBaglam) { }

        public GuvenceServisi(RentACarDbContext context) : base(context)
        {
            _paketRepo = new Repository<GuvencePaketi>(_context);
            _ekHizmetRepo = new Repository<EkHizmet>(_context);
        }

        public List<GuvencePaketi> PaketleriListele() => _paketRepo.GetAll().OrderBy(p => p.Sira).ToList();

        public GuvencePaketi? PaketGetir(int id) => _paketRepo.GetById(id);

        public List<EkHizmet> EkHizmetleriListele() => _ekHizmetRepo.GetAll().OrderBy(h => h.GunlukUcret).ToList();
    }
}
