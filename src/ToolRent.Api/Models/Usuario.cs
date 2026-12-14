using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>Usuario del sistema (empleado/administrador o cliente).</summary>
public class Usuario
{
    public int IdUsuario { get; set; }

    [Required, StringLength(100)]
    public string Nombre { get; set; } = null!;

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = null!;

    /// <summary>Hash BCrypt de la contraseña (nunca texto plano).</summary>
    [Required, StringLength(100)]
    public string PasswordHash { get; set; } = null!;

    public int IdRol { get; set; }
    public virtual Rol? IdRolNavigation { get; set; }
}
