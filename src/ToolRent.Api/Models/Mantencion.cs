using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>
/// Mantención de una herramienta. Regla de negocio: al registrarla la
/// herramienta pasa a "En Mantencion" y al finalizar vuelve a "Disponible".
/// </summary>
public class Mantencion
{
    public int IdMantencion { get; set; }

    public int IdHerramienta { get; set; }
    public virtual Herramienta? IdHerramientaNavigation { get; set; }

    [Required]
    public DateTime FechaInicio { get; set; }

    /// <summary>Null mientras la mantención está en curso.</summary>
    public DateTime? FechaFin { get; set; }

    [Required, StringLength(200)]
    public string Descripcion { get; set; } = null!;

    [Range(0, 1_000_000)]
    public decimal Costo { get; set; }
}
