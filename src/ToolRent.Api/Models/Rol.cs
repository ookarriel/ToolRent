using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>Rol de usuario: 1 = Administrador, 2 = Cliente.</summary>
public class Rol
{
    public int IdRol { get; set; }
    public string Nombre { get; set; } = null!;

    [JsonIgnore]
    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
