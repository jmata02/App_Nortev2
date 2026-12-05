using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Metas;

public record MetaSolicitudDto(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    string? Nombre,

    [Required(ErrorMessage = "El monto objetivo es obligatorio.")]
    decimal? MontoObjetivo,

    [Required(ErrorMessage = "La fecha límite es obligatoria.")]
    DateOnly? FechaLimite);