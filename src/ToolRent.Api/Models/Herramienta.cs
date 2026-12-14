using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>
/// Entidad principal del caso ToolRent: herramienta o equipo industrial.
/// Estado de inventario: Disponible | En Prestamo | En Mantencion.
/// </summary>
public class Herramienta
{
    public int IdHerramienta { get; set; }

    /// <summary>Código patrimonial único del activo (ej: TR-0001).</summary>
    [Required, StringLength(20)]
    public string CodigoPatrimonial { get; set; } = null!;

    [Required, StringLength(100)]
    public string Nombre { get; set; } = null!;

    [Required, StringLength(60)]
    public string Marca { get; set; } = null!;

    /// <summary>Tarifa de arriendo por día, en pesos.</summary>
    [Range(1, 1_000_000, ErrorMessage = "La tarifa diaria debe ser mayor a 0")]
    public decimal TarifaDiaria { get; set; }

    /// <summary>Estado de inventario: Disponible, En Prestamo o En Mantencion.</summary>
    [Required, StringLength(20)]
    public string Estado { get; set; } = "Disponible";

    public int IdCategoria { get; set; }
    public virtual Categoria? IdCategoriaNavigation { get; set; }

    [JsonIgnore]
    public virtual ICollection<Arriendo> Arriendos { get; set; } = new List<Arriendo>();

    [JsonIgnore]
    public virtual ICollection<Mantencion> Mantenciones { get; set; } = new List<Mantencion>();
}
