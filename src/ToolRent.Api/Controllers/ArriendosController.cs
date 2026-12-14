using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolRent.Api.DTOs;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>
/// Gestión de arriendos. Reglas de negocio:
///  - Solo se arrienda una herramienta Disponible (si no, 409).
///  - Al arrendar, la herramienta pasa a "En Prestamo"; al finalizar/cancelar vuelve a "Disponible".
///  - El monto total se calcula con la tarifa diaria × días.
/// Autorización: Administrador ve/gestiona todo; Cliente solo sus propios arriendos.
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class ArriendosController : ControllerBase
{
    private readonly IArriendoRepository _arriendos;
    private readonly IHerramientaRepository _herramientas;
    private readonly IClienteRepository _clientes;

    public ArriendosController(IArriendoRepository arriendos, IHerramientaRepository herramientas,
                               IClienteRepository clientes)
    {
        _arriendos = arriendos;
        _herramientas = herramientas;
        _clientes = clientes;
    }

    // GET: api/v1/Arriendos   (Admin: todos · Cliente: solo los suyos)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Arriendo>>> GetArriendos()
    {
        if (User.IsInRole("Administrador"))
            return Ok(await _arriendos.GetAllAsync());

        var cliente = await ClienteDelUsuarioAsync();
        if (cliente == null) return Forbid();

        return Ok(await _arriendos.GetByClienteAsync(cliente.IdCliente));
    }

    // GET: api/v1/Arriendos/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Arriendo>> GetArriendo(int id)
    {
        var arriendo = await _arriendos.GetByIdCompletoAsync(id);
        if (arriendo == null) return NotFound(new { mensaje = $"No existe el arriendo {id}" });

        if (!User.IsInRole("Administrador"))
        {
            var cliente = await ClienteDelUsuarioAsync();
            if (cliente == null || arriendo.IdCliente != cliente.IdCliente)
                return Forbid(); // 403: autenticado, pero no es su arriendo
        }

        return Ok(arriendo);
    }

    // POST: api/v1/Arriendos
    [HttpPost]
    public async Task<IActionResult> PostArriendo([FromBody] ArriendoInput input)
    {
        if (input.FechaFin <= input.FechaInicio)
            return BadRequest(new { mensaje = "La fecha de fin debe ser posterior a la de inicio" });

        // Cliente: solo puede arrendar para sí mismo
        var idCliente = input.IdCliente;
        if (!User.IsInRole("Administrador"))
        {
            var propio = await ClienteDelUsuarioAsync();
            if (propio == null) return Forbid();
            idCliente = propio.IdCliente;
        }
        else if (!await _clientes.ExistsAsync(c => c.IdCliente == idCliente))
        {
            return BadRequest(new { mensaje = "El cliente indicado no existe" });
        }

        var herramienta = await _herramientas.GetByIdAsync(input.IdHerramienta);
        if (herramienta == null)
            return NotFound(new { mensaje = "No existe la herramienta indicada" });

        // Regla de negocio central del caso: sin doble asignación
        if (herramienta.Estado != "Disponible")
            return Conflict(new { mensaje = $"La herramienta no está disponible (estado: {herramienta.Estado})" });

        var dias = (input.FechaFin.Date - input.FechaInicio.Date).Days;
        if (dias < 1) dias = 1;

        var arriendo = new Arriendo
        {
            IdHerramienta = input.IdHerramienta,
            IdCliente = idCliente,
            FechaInicio = input.FechaInicio,
            FechaFin = input.FechaFin,
            Estado = "Vigente",
            MontoTotal = herramienta.TarifaDiaria * dias
        };

        await _arriendos.AddAsync(arriendo);

        herramienta.Estado = "En Prestamo"; // cambia el estado del inventario
        _herramientas.Update(herramienta);
        await _herramientas.SaveChangesAsync();

        return CreatedAtAction(nameof(GetArriendo), new { id = arriendo.IdArriendo }, arriendo);
    }

    // PUT: api/v1/Arriendos/5/finalizar   (solo Administrador)
    [HttpPut("{id}/finalizar")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Finalizar(int id)
    {
        var arriendo = await _arriendos.GetByIdCompletoAsync(id);
        if (arriendo == null) return NotFound(new { mensaje = $"No existe el arriendo {id}" });

        if (arriendo.Estado != "Vigente")
            return Conflict(new { mensaje = "El arriendo ya no está vigente" });

        arriendo.FechaFin = DateTime.UtcNow;
        arriendo.Estado = "Finalizado";
        var dias = Math.Max((arriendo.FechaFin.Value.Date - arriendo.FechaInicio.Date).Days, 1);
        arriendo.MontoTotal = arriendo.IdHerramientaNavigation!.TarifaDiaria * dias;

        var herramienta = arriendo.IdHerramientaNavigation;
        herramienta!.Estado = "Disponible"; // vuelve al inventario

        _arriendos.Update(arriendo);
        _herramientas.Update(herramienta);
        await _arriendos.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/v1/Arriendos/5   (solo Administrador, y solo histórico)
    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> DeleteArriendo(int id)
    {
        var arriendo = await _arriendos.GetByIdAsync(id);
        if (arriendo == null) return NotFound(new { mensaje = $"No existe el arriendo {id}" });

        if (arriendo.Estado == "Vigente")
            return Conflict(new { mensaje = "Finalice o cancele el arriendo antes de eliminarlo" });

        _arriendos.Remove(arriendo);
        await _arriendos.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Resuelve el registro de Cliente asociado al usuario autenticado (por su email, claim sub).</summary>
    private async Task<Cliente?> ClienteDelUsuarioAsync()
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email)) return null;
        return await _clientes.GetByEmailAsync(email);
    }
}
