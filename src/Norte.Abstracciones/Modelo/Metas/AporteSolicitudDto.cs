using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Metas;

public record AporteSolicitudDto(
    [Required(ErrorMessage = "El monto del aporte es obligatorio.")]
    decimal? Monto,

    [Required(ErrorMessage = "La fecha del aporte es obligatoria.")]
    DateOnly? Fecha);