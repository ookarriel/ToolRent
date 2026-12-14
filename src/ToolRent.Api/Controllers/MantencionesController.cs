using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolRent.Api.DTOs;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>
/// Gestión de mantenciones. Reglas de negocio:
///  - Al registrar una mantención, la herramienta pasa a "En Mantencion".
///  - Al finalizar, vuelve a "Disponible".
/// Solo Administrador.
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
public class MantencionesController : ControllerBase
{
    private readonly IMantencionRepository _mantenciones;
    private readonly IHerramientaRepository _herramientas;

    public MantencionesController(IMantencionRepository mantenciones, IHerramientaRepository herramientas)
    {
        _mantenciones = mantenciones;
        _herramientas = herramientas;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Mantencion>>> GetMantenciones()
        => Ok(await _mantenciones.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<Mantencion>> GetMantencion(int id)
    {
        var mantencion = await _mantenciones.GetByIdCompletoAsync(id);
        if (mantencion == null) return NotFound(new { mensaje = $"No existe la mantención {id}" });
        return Ok(mantencion);
    }

    [HttpPost]
    public async Task<IActionResult> PostMantencion([FromBody] MantencionInput input)
    {
        var herramienta = await _herramientas.GetByIdAsync(input.IdHerramienta);
        if (herramienta == null)
            return NotFound(new { mensaje = "No existe la herramienta indicada" });

        if (herramienta.Estado == "En Prestamo")
            return Conflict(new { mensaje = "No se puede enviar a mantención una herramienta arrendada" });

        var mantencion = new Mantencion
        {
            IdHerramienta = input.IdHerramienta,
            FechaInicio = input.FechaInicio,
            Descripcion = input.Descripcion,
            Costo = input.Costo
        };

        await _mantenciones.AddAsync(mantencion);

        herramienta.Estado = "En Mantencion";
        _herramientas.Update(herramienta);
        await _herramientas.SaveChangesAsync();

        return CreatedAtAction(nameof(GetMantencion), new { id = mantencion.IdMantencion }, mantencion);
    }

    // PUT: api/v1/Mantenciones/5/finalizar
    [HttpPut("{id}/finalizar")]
    public async Task<IActionResult> Finalizar(int id)
    {
        var mantencion = await _mantenciones.GetByIdCompletoAsync(id);
        if (mantencion == null) return NotFound(new { mensaje = $"No existe la mantención {id}" });

        if (mantencion.FechaFin != null)
            return Conflict(new { mensaje = "La mantención ya está finalizada" });

        mantencion.FechaFin = DateTime.UtcNow;
        mantencion.IdHerramientaNavigation!.Estado = "Disponible";

        _mantenciones.Update(mantencion);
        _herramientas.Update(mantencion.IdHerramientaNavigation);
        await _mantenciones.SaveChangesAsync();

        return NoContent();
    }
}
