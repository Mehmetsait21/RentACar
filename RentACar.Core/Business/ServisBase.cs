using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Tüm servislerin ortak temel sınıfı.
    /// Veritabanı bağlamı (DbContext) sadece Business katmanında yaşar;
    /// UI formları servisleri kullanır, DbContext'e hiç dokunmaz.
    /// </summary>
    public abstract class ServisBase
    {
        // Masaüstü uygulaması tek kullanıcılıdır. Tüm servisler AYNI bağlamı paylaşır;
        // böylece bir formda yapılan değişiklik (ör. araç kirada oldu) diğer formlarda da
        // hemen görünür, farklı bağlamlarda eski veri kalmaz.
        private static RentACarDbContext? _paylasilanContext;

        /// <summary>Masaüstü uygulamasının ortak (tek) bağlamı. Web gibi çok kullanıcılı ortamlar bunu kullanmaz; her istek için kendi bağlamını verir.</summary>
        protected static RentACarDbContext PaylasilanBaglam => _paylasilanContext ??= new RentACarDbContext();

        protected readonly RentACarDbContext _context;

        protected ServisBase()
            : this(PaylasilanBaglam)
        {
        }

        // İstenirse farklı bir bağlamla da çalışılabilir (ör. test için)
        protected ServisBase(RentACarDbContext context)
        {
            _context = context;
        }

        /// <summary>Kaydı getirir; yoksa iş kuralı hatası fırlatır.</summary>
        protected static T KayitGetir<T>(IRepository<T> repo, int id, string kayitAdi) where T : BaseEntity
        {
            return repo.GetById(id)
                ?? throw new IsKuraliException($"{kayitAdi} bulunamadı.");
        }

        /// <summary>
        /// Kaydın veritabanındaki (henüz kaydedilmemiş değişikliklerden önceki) değerlerini getirir.
        /// Formda nesne değiştirilmiş olsa bile kural kontrolü gerçek kayıtlı veriye göre yapılır.
        /// </summary>
        protected Dictionary<string, object?> KayitliDegerler(BaseEntity entity, string kayitAdi)
        {
            var degerler = _context.Entry(entity).GetDatabaseValues()
                ?? throw new IsKuraliException($"Güncellenecek {kayitAdi} bulunamadı.");

            // Property adı -> değer sözlüğü (ör. "Durum" -> AracDurumu.Kirada)
            return degerler.Properties.ToDictionary(p => p.Name, p => degerler[p]);
        }

        /// <summary>
        /// Kural ihlalinde nesnedeki kaydedilmemiş değişiklikleri geri alır;
        /// böylece formdaki listede yanlış (kaydedilmemiş) bilgi görünmez.
        /// </summary>
        protected void DegisiklikleriGeriAl(BaseEntity entity)
        {
            var kayit = _context.Entry(entity);
            if (kayit.State != EntityState.Detached && kayit.State != EntityState.Added)
                kayit.Reload();
        }
    }
}
