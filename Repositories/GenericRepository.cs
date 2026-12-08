using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext _context;
    protected readonly DbSet<T> _set;

    // Utilisé par le conteneur : on choisit le contexte qui gère l'entité T.
    public GenericRepository(IEnumerable<DbContext> contexts)
    {
        _context = contexts.FirstOrDefault(c => c.Model.FindEntityType(typeof(T)) != null)
            ?? throw new InvalidOperationException(
                $"Aucun DbContext enregistré ne gère l'entité {typeof(T).Name}.");
        _set = _context.Set<T>();
    }

    // Utilisé par les repositories spécifiques (MovieRepository...) qui imposent leur contexte.
    protected GenericRepository(DbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public async Task<IEnumerable<T>> GetAllAsync()
        => await _set.ToListAsync();

    public async Task<T?> GetByIdAsync(object id)
        => await _set.FindAsync(id);

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _set.Where(predicate).ToListAsync();

    public async Task AddAsync(T entity)
        => await _set.AddAsync(entity);

    public void Update(T entity)
        => _set.Update(entity);

    public void Remove(T entity)
        => _set.Remove(entity);
    public IQueryable<T> Query()
        => _set.AsNoTracking();
}