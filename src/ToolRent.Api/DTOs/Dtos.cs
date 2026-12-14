using System.ComponentModel.DataAnnotations;

namespace ToolRent.Api.DTOs;

// Nota: los atributos van sobre los PARÁMETROS del record (sin [property:]),
// porque así los lee el validador de modelo de ASP.NET Core.

// ---- Auth ----
public record LoginRequest([Required, EmailAddress] string Email,
                           [Required] string Password);

public record RegistroRequest([Required, StringLength(100)] string Nombre,
                              [Required, EmailAddress, StringLength(100)] string Email,
                              [Required, StringLength(100), MinLength(8)] string Password);

// ---- Herramienta ----
public record HerramientaInput(
    [Required, StringLength(20)] string CodigoPatrimonial,
    [Required, StringLength(100)] string Nombre,
    [Required, StringLength(60)] string Marca,
    [Range(1, 1_000_000)] decimal TarifaDiaria,
    [Required] int IdCategoria);

// ---- Cliente ----
public record ClienteInput(
    [Required, StringLength(100)] string Nombre,
    [Required, EmailAddress, StringLength(100)] string Email,
    [StringLength(20)] string? Telefono);

// ---- Arriendo ----
public record ArriendoInput(
    [Required] int IdHerramienta,
    [Required] int IdCliente,
    [Required] DateTime FechaInicio,
    [Required] DateTime FechaFin);

// ---- Mantencion ----
public record MantencionInput(
    [Required] int IdHerramienta,
    [Required] DateTime FechaInicio,
    [Required, StringLength(200)] string Descripcion,
    [Range(0, 1_000_000)] decimal Costo);
