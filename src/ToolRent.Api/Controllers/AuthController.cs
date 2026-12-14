using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using ToolRent.Api.DTOs;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

namespace ToolRent.Api.Controllers;

/// <summary>Autenticación: emite el JWT con el rol del usuario como claim.</summary>
[Route("api/v1/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IConfiguration _config;

    public AuthController(IUsuarioRepository usuarios, IConfiguration config)
    {
        _usuarios = usuarios;
        _config = config;
    }

    /// <summary>Login. Devuelve un JWT válido por 60 minutos.</summary>
    /// <remarks>Credenciales sembradas por defecto (ver README): admin@toolrent.cl / Admin2026*</remarks>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var usuario = await _usuarios.GetByEmailAsync(req.Email);

        // Mensaje genérico: no revelar si el email existe o si la clave falló
        if (usuario == null || !BCrypt.Net.BCrypt.Verify(req.Password, usuario.PasswordHash))
            return Unauthorized(new { mensaje = "Credenciales incorrectas" });

        var token = GenerarToken(usuario);
        return Ok(new { token, rol = usuario.IdRolNavigation?.Nombre, nombre = usuario.Nombre });
    }

    /// <summary>Registro de un nuevo usuario con rol Cliente (los administradores se crean por seed).</summary>
    [AllowAnonymous]
    [HttpPost("registro")]
    public async Task<IActionResult> Registro([FromBody] RegistroRequest req)
    {
        if (await _usuarios.ExistsAsync(u => u.Email == req.Email))
            return Conflict(new { mensaje = "El email ya está registrado" });

        var usuario = new Usuario
        {
            Nombre = req.Nombre,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            IdRol = 2 // Cliente
        };

        await _usuarios.AddAsync(usuario);
        return Ok(new { mensaje = "Usuario creado con éxito" });
    }

    private string GenerarToken(Usuario usuario)
    {
        // Los claims reales del usuario viajan dentro del token firmado
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Email),
            new Claim("nombre", usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.IdRolNavigation?.Nombre ?? "Cliente")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(60),
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            SigningCredentials = creds
        });

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
