namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>Una deuda con su estado y su avance ya calculados: la web solo los muestra.</summary>
public record DeudaRespuestaDto(
    Guid Id,
    string Nombre,
    TipoDeuda Tipo,
    decimal MontoTotal,
    decimal MontoPendiente,
    decimal PorcentajePagado,
    DateOnly FechaVencimiento,
    bool EsRecurrente,
    EstadoPago Estado,
    Guid? CategoriaId,
    string? CategoriaNombre, // null = "Sin categoría"
    bool EsActiva,
    uint Version);           // se devuelve al editar para detectar cambios (409)
