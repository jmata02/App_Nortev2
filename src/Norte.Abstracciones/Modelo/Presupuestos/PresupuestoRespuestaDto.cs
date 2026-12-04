namespace Norte.Abstracciones.Modelo.Presupuestos;

/// <summary>Un presupuesto del mes con lo gastado, el porcentaje usado y su estado.</summary>
public record PresupuestoRespuestaDto(
    Guid Id,
    Guid CategoriaId,
    string Categoria,
    int Anio,
    int Mes,
    decimal MontoLimite,
    decimal Gastado,
    decimal PorcentajeUsado,
    EstadoPresupuesto Estado);
