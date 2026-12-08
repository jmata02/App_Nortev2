namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>Un pago del historial de una deuda. EsAutomatico: lo registró la tarea de recurrentes.</summary>
public record PagoRespuestaDto(Guid Id, decimal Monto, DateOnly Fecha, bool EsAutomatico);
