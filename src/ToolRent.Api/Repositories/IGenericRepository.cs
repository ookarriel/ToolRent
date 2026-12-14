using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ToolRent.Api.Models;

namespace ToolRent.Api.Repositories;

/// <summary>
/// Repositorio genérico: aísla el acceso a datos (EF Core) del resto de la
/// aplicación. Los controladores no conocen el DbContext.
/// </summary>
public interface IGenericRepository<T> where T : class
{
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    Task<T> AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();
}

/// <summary>Implementación genérica sobre el DbContext.</summary>
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly ToolRentDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ToolRentDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
        => await _dbSet.AsNoTracking().ToListAsync();

    public virtual async Task<T?> GetByIdAsync(int id)
        => await _dbSet.FindAsync(id);

    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.AsNoTracking().Where(predicate).ToListAsync();

    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.AnyAsync(predicate);

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public virtual void Update(T entity) => _dbSet.Update(entity);

    public virtual void Remove(T entity) => _dbSet.Remove(entity);

    public virtual Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
