using Microsoft.EntityFrameworkCore;
using ToolRent.Api.Models;

namespace ToolRent.Api.Repositories;

public interface ICategoriaRepository : IGenericRepository<Categoria> { }

public class CategoriaRepository : GenericRepository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(ToolRentDbContext context) : base(context) { }
}

public interface IClienteRepository : IGenericRepository<Cliente>
{
    Task<bool> EmailExisteAsync(string email);
    Task<Cliente?> GetByEmailAsync(string email);
}

public class ClienteRepository : GenericRepository<Cliente>, IClienteRepository
{
    public ClienteRepository(ToolRentDbContext context) : base(context) { }

    public async Task<bool> EmailExisteAsync(string email)
        => await _dbSet.AnyAsync(c => c.Email == email);

    public async Task<Cliente?> GetByEmailAsync(string email)
        => await _dbSet.FirstOrDefaultAsync(c => c.Email == email);
}

public interface IUsuarioRepository : IGenericRepository<Usuario>
{
    Task<Usuario?> GetByEmailAsync(string email);
}

public class UsuarioRepository : GenericRepository<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(ToolRentDbContext context) : base(context) { }

    public async Task<Usuario?> GetByEmailAsync(string email)
        => await _dbSet.Include(u => u.IdRolNavigation)
                       .FirstOrDefaultAsync(u => u.Email == email);
}
