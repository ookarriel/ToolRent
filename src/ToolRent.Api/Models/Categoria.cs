using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>Categoría o tipo de herramienta (ej: Taladro, Compresor, Maquinaria pesada).</summary>
public class Categoria
{
    public int IdCategoria { get; set; }

    [Required, StringLength(50)]
    public string Nombre { get; set; } = null!;

    [JsonIgnore]
    public virtual ICollection<Herramienta> Herramientas { get; set; } = new List<Herramienta>();
}
