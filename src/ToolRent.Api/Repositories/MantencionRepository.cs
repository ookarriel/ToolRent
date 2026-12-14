using Microsoft.EntityFrameworkCore;
using ToolRent.Api.Models;

namespace ToolRent.Api.Repositories;

public interface IMantencionRepository : IGenericRepository<Mantencion>
{
    Task<Mantencion?> GetByIdCompletoAsync(int id);
}

public class MantencionRepository : GenericRepository<Mantencion>, IMantencionRepository
{
    public MantencionRepository(ToolRentDbContext context) : base(context) { }

    public async Task<Mantencion?> GetByIdCompletoAsync(int id)
        => await _dbSet.Include(m => m.IdHerramientaNavigation)
                       .FirstOrDefaultAsync(m => m.IdMantencion == id);
}
