using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolRent.Api.DTOs;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>CRUD de clientes. Solo Administrador.</summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
public class ClientesController : ControllerBase
{
    private readonly IClienteRepository _clientes;

    public ClientesController(IClienteRepository clientes) => _clientes = clientes;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Cliente>>> GetClientes()
        => Ok(await _clientes.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<Cliente>> GetCliente(int id)
    {
        var cliente = await _clientes.GetByIdAsync(id);
        if (cliente == null) return NotFound(new { mensaje = $"No existe el cliente {id}" });
        return Ok(cliente);
    }

    [HttpPost]
    public async Task<IActionResult> PostCliente([FromBody] ClienteInput input)
    {
        if (await _clientes.EmailExisteAsync(input.Email))
            return Conflict(new { mensaje = "El email ya está registrado" });

        var cliente = new Cliente { Nombre = input.Nombre, Email = input.Email, Telefono = input.Telefono };
        await _clientes.AddAsync(cliente);
        return CreatedAtAction(nameof(GetCliente), new { id = cliente.IdCliente }, cliente);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> PutCliente(int id, [FromBody] ClienteInput input)
    {
        var cliente = await _clientes.GetByIdAsync(id);
        if (cliente == null) return NotFound(new { mensaje = $"No existe el cliente {id}" });

        if (await _clientes.EmailExisteAsync(input.Email)
            && !string.Equals(cliente.Email, input.Email, StringComparison.OrdinalIgnoreCase))
            return Conflict(new { mensaje = "El email ya pertenece a otro cliente" });

        cliente.Nombre = input.Nombre;
        cliente.Email = input.Email;
        cliente.Telefono = input.Telefono;

        await _clientes.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCliente(int id)
    {
        var cliente = await _clientes.GetByIdAsync(id);
        if (cliente == null) return NotFound(new { mensaje = $"No existe el cliente {id}" });

        try
        {
            _clientes.Remove(cliente);
            await _clientes.SaveChangesAsync();
        }
        catch
        {
            return Conflict(new { mensaje = "El cliente tiene arriendos registrados" });
        }

        return NoContent();
    }
}
