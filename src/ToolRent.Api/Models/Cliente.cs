using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>Cliente de la empresa que arrienda herramientas.</summary>
public class Cliente
{
    public int IdCliente { get; set; }

    [Required, StringLength(100)]
    public string Nombre { get; set; } = null!;

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    public string? Telefono { get; set; }

    [JsonIgnore]
    public virtual ICollection<Arriendo> Arriendos { get; set; } = new List<Arriendo>();
}
