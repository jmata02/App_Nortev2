using System.ComponentModel.DataAnnotations;
using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Movimientos;

public record MovimientoSolicitudDto(
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    Guid? CategoriaId,

    [Required(ErrorMessage = "El tipo de movimiento es obligatorio.")]
    TipoMovimiento? Tipo,

    [Required(ErrorMessage = "El monto es obligatorio.")]
    decimal? Monto,

    [Required(ErrorMessage = "La fecha es obligatoria.")]
    DateOnly? Fecha,

    [StringLength(250)]
    string? Descripcion);