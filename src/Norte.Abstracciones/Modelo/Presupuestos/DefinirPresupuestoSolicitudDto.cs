using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Presupuestos;

/// <summary>
/// Crea o cambia el límite de una categoría en un mes. Sin año ni mes se usa el mes actual.
/// [ApiController] responde 400 si no se cumplen las validaciones.
/// </summary>
public record DefinirPresupuestoSolicitudDto(
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    Guid? CategoriaId,

    [Required(ErrorMessage = "El límite es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El límite debe ser mayor que cero.")]
    decimal? MontoLimite,

    [Range(2000, 2100, ErrorMessage = "El año debe estar entre 2000 y 2100.")]
    int? Anio,

    [Range(1, 12, ErrorMessage = "El mes debe estar entre 1 y 12.")]
    int? Mes);
