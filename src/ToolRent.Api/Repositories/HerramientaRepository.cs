using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ToolRent.Api.Models;

namespace ToolRent.Api.Repositories;

/// <summary>Repositorio de herramientas, con las reglas del dominio.</summary>
public interface IHerramientaRepository : IGenericRepository<Herramienta>
{
    Task<Herramienta?> GetByIdWithCategoriaAsync(int id);
    Task<bool> CodigoPatrimonialExisteAsync(string codigo);
}

public class HerramientaRepository : GenericRepository<Herramienta>, IHerramientaRepository
{
    public HerramientaRepository(ToolRentDbContext context) : base(context) { }

    /// <summary>Trae la herramienta con su categoría (JOIN) y con tracking para poder modificarla.</summary>
    public async Task<Herramienta?> GetByIdWithCategoriaAsync(int id)
        => await _dbSet.Include(h => h.IdCategoriaNavigation)
                       .FirstOrDefaultAsync(h => h.IdHerramienta == id);

    public async Task<bool> CodigoPatrimonialExisteAsync(string codigo)
        => await _dbSet.AnyAsync(h => h.CodigoPatrimonial == codigo);
}
