using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>Un abono a una deuda. Sin fecha se toma la de hoy; una fecha futura se rechaza.</summary>
public record PagoSolicitudDto(
    [Required(ErrorMessage = "El monto del pago es obligatorio.")]
    decimal? Monto,

    DateOnly? Fecha);
