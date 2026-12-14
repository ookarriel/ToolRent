using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ToolRent.Api.Models;

/// <summary>
/// Arriendo de una herramienta a un cliente.
/// Regla de negocio: solo se puede arrendar una herramienta Disponible;
/// al arrendar pasa a "En Prestamo" y al finalizar vuelve a "Disponible".
/// </summary>
public class Arriendo
{
    public int IdArriendo { get; set; }

    public int IdHerramienta { get; set; }
    public virtual Herramienta? IdHerramientaNavigation { get; set; }

    public int IdCliente { get; set; }
    public virtual Cliente? IdClienteNavigation { get; set; }

    [Required]
    public DateTime FechaInicio { get; set; }

    /// <summary>Null mientras el arriendo está vigente.</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Vigente | Finalizado | Cancelado.</summary>
    [Required, StringLength(20)]
    public string Estado { get; set; } = "Vigente";

    /// <summary>Monto calculado: tarifa diaria × días. Se cierra al finalizar.</summary>
    public decimal MontoTotal { get; set; }
}
