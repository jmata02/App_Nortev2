namespace Norte.Abstracciones.Modelo.Metas;

public record MetaRespuestaDto(
    Guid Id,
    string Nombre,
    decimal MontoObjetivo,
    DateOnly FechaLimite,
    decimal MontoAhorrado,
    decimal PorcentajeAvance,
    bool EstaCompletada,
    IReadOnlyList<AporteRespuestaDto> Aportes);

public record AporteRespuestaDto(
    Guid Id,
    decimal Monto,
    DateOnly Fecha);