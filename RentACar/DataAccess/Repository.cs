using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RentACar.Entities;

namespace RentACar.DataAccess
{
    /// <summary>
    /// IRepository arayüzünün generic uygulaması.
    /// Tek bir sınıf; Arac, Musteri, Kiralama... tüm tablolar için çalışır.
    /// </summary>
    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        // protected: ileride bu sınıftan türeyen özel repository'ler de kullanabilsin
        protected readonly RentACarDbContext _context;
        protected readonly DbSet<T> _tablo;

        public Repository(RentACarDbContext context)
        {
            _context = context;
            _tablo = context.Set<T>();   // T hangi tipse o tabloyu seç
        }

        public List<T> GetAll(params Expression<Func<T, object>>[] iliskiler)
        {
            return IliskileriEkle(iliskiler).ToList();
        }

        public T? GetById(int id)
        {
            return _tablo.Find(id);
        }

        public List<T> Find(Expression<Func<T, bool>> kosul, params Expression<Func<T, object>>[] iliskiler)
        {
            return IliskileriEkle(iliskiler).Where(kosul).ToList();
        }

        // İstenen her ilişki için sorguya Include ekler (ör. aracın Kategori'si)
        private IQueryable<T> IliskileriEkle(Expression<Func<T, object>>[] iliskiler)
        {
            IQueryable<T> sorgu = _tablo;
            foreach (var iliski in iliskiler)
                sorgu = sorgu.Include(iliski);
            return sorgu;
        }

        public void Add(T entity)
        {
            try
            {
                _tablo.Add(entity);
                _context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                // Başarısız kaydı bağlamdan çıkar ki sonraki işlemleri bozmasın
                _context.Entry(entity).State = EntityState.Detached;
                throw new InvalidOperationException(
                    "Kayıt eklenemedi. Aynı plaka/TC Kimlik No ile kayıt olabilir.", ex);
            }
        }

        public void Update(T entity)
        {
            try
            {
                _tablo.Update(entity);
                _context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                throw new InvalidOperationException("Kayıt güncellenemedi.", ex);
            }
        }

        public void Delete(int id)
        {
            T? entity = _tablo.Find(id);
            if (entity == null)
                throw new KeyNotFoundException("Silinecek kayıt bulunamadı.");

            try
            {
                _tablo.Remove(entity);
                _context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                // Silme geri alınır; kayıt bağlamda eski haline döner
                _context.Entry(entity).State = EntityState.Unchanged;
                throw new InvalidOperationException(
                    "Kayıt silinemedi. Bu kayda bağlı başka kayıtlar olabilir.", ex);
            }
        }
    }
}
