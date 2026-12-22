using System.Linq.Expressions;

namespace UgurEgitim.Repositories
{
    public interface IRepository<T> where T : class
    {
        List<T> GetAll(Expression<Func<T, bool>>? filter = null, string? includeProperties = null);
        T? Get(Expression<Func<T, bool>> filter, string? includeProperties = null);
        T? GetById(int id);
        void Add(T entity);
        void Update(T entity);
        void Delete(T entity);
        bool Any(Expression<Func<T, bool>> filter);
        int Count(Expression<Func<T, bool>>? filter = null);
    }
}
