using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;

namespace Norte.Abstracciones.Flujo;

public interface ITransaccionFlujo
{
    Task<IReadOnlyList<MovimientoRespuestaDto>> ListarAsync(
        Guid usuarioId,
        DateOnly? desde,
        DateOnly? hasta,
        Guid? categoriaId,
        TipoMovimiento? tipo);

    Task<MovimientoRespuestaDto> CrearAsync(
        Guid usuarioId,
        MovimientoSolicitudDto solicitud);

    Task<MovimientoRespuestaDto> EditarAsync(
        Guid usuarioId,
        Guid id,
        MovimientoSolicitudDto solicitud);

    Task EliminarAsync(Guid usuarioId, Guid id);
}