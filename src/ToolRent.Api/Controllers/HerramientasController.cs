using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToolRent.Api.DTOs;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>
/// CRUD completo del recurso principal del caso: Herramienta.
/// Lectura: cualquier usuario autenticado. Escritura: solo Administrador.
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class HerramientasController : ControllerBase
{
    private readonly IHerramientaRepository _herramientas;
    private readonly ICategoriaRepository _categorias;

    public HerramientasController(IHerramientaRepository herramientas, ICategoriaRepository categorias)
    {
        _herramientas = herramientas;
        _categorias = categorias;
    }

    // GET: api/v1/Herramientas
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Herramienta>>> GetHerramientas([FromQuery] string? estado)
    {
        var lista = string.IsNullOrEmpty(estado)
            ? await _herramientas.GetAllAsync()
            : await _herramientas.FindAsync(h => h.Estado == estado);
        return Ok(lista);
    }

    // GET: api/v1/Herramientas/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Herramienta>> GetHerramienta(int id)
    {
        var herramienta = await _herramientas.GetByIdWithCategoriaAsync(id);
        if (herramienta == null) return NotFound(new { mensaje = $"No existe la herramienta {id}" });
        return Ok(herramienta);
    }

    // POST: api/v1/Herramientas
    [HttpPost]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> PostHerramienta([FromBody] HerramientaInput input)
    {
        if (!await _categorias.ExistsAsync(c => c.IdCategoria == input.IdCategoria))
            return BadRequest(new { mensaje = "La categoría indicada no existe" });

        if (await _herramientas.CodigoPatrimonialExisteAsync(input.CodigoPatrimonial))
            return Conflict(new { mensaje = "El código patrimonial ya está registrado" });

        var herramienta = new Herramienta
        {
            CodigoPatrimonial = input.CodigoPatrimonial,
            Nombre = input.Nombre,
            Marca = input.Marca,
            TarifaDiaria = input.TarifaDiaria,
            IdCategoria = input.IdCategoria,
            Estado = "Disponible" // toda herramienta nueva entra disponible
        };

        await _herramientas.AddAsync(herramienta);
        return CreatedAtAction(nameof(GetHerramienta), new { id = herramienta.IdHerramienta }, herramienta);
    }

    // PUT: api/v1/Herramientas/5
    [HttpPut("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> PutHerramienta(int id, [FromBody] HerramientaInput input)
    {
        var herramienta = await _herramientas.GetByIdWithCategoriaAsync(id);
        if (herramienta == null) return NotFound(new { mensaje = $"No existe la herramienta {id}" });

        if (!await _categorias.ExistsAsync(c => c.IdCategoria == input.IdCategoria))
            return BadRequest(new { mensaje = "La categoría indicada no existe" });

        // el código no se puede duplicar (ni "robar" de otra herramienta)
        if (await _herramientas.CodigoPatrimonialExisteAsync(input.CodigoPatrimonial)
            && !string.Equals(herramienta.CodigoPatrimonial, input.CodigoPatrimonial))
            return Conflict(new { mensaje = "El código patrimonial ya está registrado en otra herramienta" });

        herramienta.CodigoPatrimonial = input.CodigoPatrimonial;
        herramienta.Nombre = input.Nombre;
        herramienta.Marca = input.Marca;
        herramienta.TarifaDiaria = input.TarifaDiaria;
        herramienta.IdCategoria = input.IdCategoria;

        try
        {
            await _herramientas.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return StatusCode(409, new { mensaje = "La herramienta fue modificada por otro proceso" });
        }

        return NoContent();
    }

    // DELETE: api/v1/Herramientas/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> DeleteHerramienta(int id)
    {
        var herramienta = await _herramientas.GetByIdAsync(id);
        if (herramienta == null) return NotFound(new { mensaje = $"No existe la herramienta {id}" });

        if (herramienta.Estado == "En Prestamo")
            return Conflict(new { mensaje = "No se puede eliminar una herramienta arrendada" });

        try
        {
            _herramientas.Remove(herramienta);
            await _herramientas.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // FK restrict: tiene arriendos/mantenciones históricas
            return Conflict(new { mensaje = "La herramienta tiene registros históricos y no puede eliminarse" });
        }

        return NoContent();
    }
}
