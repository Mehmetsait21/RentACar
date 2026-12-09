using System.Linq.Expressions;
using RentACar.Entities;

namespace RentACar.DataAccess
{
    /// <summary>
    /// Tüm varlıklar için ortak veri erişim sözleşmesi (interface).
    /// T: generic tip parametresi; "where T : BaseEntity" kısıtı sayesinde
    /// sadece BaseEntity'den türeyen sınıflar kullanılabilir.
    /// </summary>
    public interface IRepository<T> where T : BaseEntity
    {
        List<T> GetAll();
        T? GetById(int id);

        // Koşula göre filtreleme: ör. Find(a => a.Durum == AracDurumu.Musait)
        List<T> Find(Expression<Func<T, bool>> kosul);

        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}
