using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>CRUD de categorías. Solo Administrador.</summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaRepository _categorias;

    public CategoriasController(ICategoriaRepository categorias) => _categorias = categorias;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Categoria>>> GetCategorias()
        => Ok(await _categorias.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<Categoria>> GetCategoria(int id)
    {
        var categoria = await _categorias.GetByIdAsync(id);
        if (categoria == null) return NotFound(new { mensaje = $"No existe la categoría {id}" });
        return Ok(categoria);
    }

    [HttpPost]
    public async Task<IActionResult> PostCategoria([FromBody] Categoria categoria)
    {
        if (await _categorias.ExistsAsync(c => c.Nombre == categoria.Nombre))
            return Conflict(new { mensaje = "La categoría ya existe" });

        await _categorias.AddAsync(categoria);
        return CreatedAtAction(nameof(GetCategoria), new { id = categoria.IdCategoria }, categoria);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> PutCategoria(int id, [FromBody] Categoria categoria)
    {
        if (id != categoria.IdCategoria) return BadRequest(new { mensaje = "El id de la ruta no coincide" });

        _categorias.Update(categoria);
        await _categorias.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategoria(int id)
    {
        var categoria = await _categorias.GetByIdAsync(id);
        if (categoria == null) return NotFound(new { mensaje = $"No existe la categoría {id}" });

        try
        {
            _categorias.Remove(categoria);
            await _categorias.SaveChangesAsync();
        }
        catch
        {
            return Conflict(new { mensaje = "La categoría tiene herramientas asociadas" });
        }

        return NoContent();
    }
}
