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
        // iliskiler: birlikte yüklenecek bağlı tablolar (isteğe bağlı)
        // ör. GetAll(a => a.Kategori) -> araçlar kategorileriyle birlikte gelir
        List<T> GetAll(params Expression<Func<T, object>>[] iliskiler);
        T? GetById(int id);

        // Koşula göre filtreleme: ör. Find(a => a.Durum == AracDurumu.Musait)
        List<T> Find(Expression<Func<T, bool>> kosul, params Expression<Func<T, object>>[] iliskiler);

        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}
