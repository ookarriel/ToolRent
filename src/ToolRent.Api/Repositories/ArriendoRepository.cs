using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ToolRent.Api.Models;

namespace ToolRent.Api.Repositories;

public interface IArriendoRepository : IGenericRepository<Arriendo>
{
    Task<Arriendo?> GetByIdCompletoAsync(int id);
    Task<IEnumerable<Arriendo>> GetByClienteAsync(int idCliente);
}

public class ArriendoRepository : GenericRepository<Arriendo>, IArriendoRepository
{
    public ArriendoRepository(ToolRentDbContext context) : base(context) { }

    /// <summary>Arriendo con su herramienta y cliente (JOIN), con tracking para modificarlo.</summary>
    public async Task<Arriendo?> GetByIdCompletoAsync(int id)
        => await _dbSet.Include(a => a.IdHerramientaNavigation)
                       .Include(a => a.IdClienteNavigation)
                       .FirstOrDefaultAsync(a => a.IdArriendo == id);

    public async Task<IEnumerable<Arriendo>> GetByClienteAsync(int idCliente)
        => await _dbSet.Include(a => a.IdHerramientaNavigation)
                       .Where(a => a.IdCliente == idCliente)
                       .AsNoTracking()
                       .ToListAsync();
}
