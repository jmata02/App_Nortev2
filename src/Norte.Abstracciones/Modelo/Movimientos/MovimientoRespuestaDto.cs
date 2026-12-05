using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Movimientos;

public record MovimientoRespuestaDto(
    Guid Id,
    Guid CategoriaId,
    string Categoria,
    TipoMovimiento Tipo,
    decimal Monto,
    DateOnly Fecha,
    string? Descripcion);