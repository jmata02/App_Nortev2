using Norte.Abstracciones.Modelo.Metas;

namespace Norte.Abstracciones.Flujo;

public interface IMetaAhorroFlujo
{
    Task<IReadOnlyList<MetaRespuestaDto>> ListarAsync(
        Guid usuarioId);

    Task<MetaRespuestaDto> CrearAsync(
        Guid usuarioId, MetaSolicitudDto solicitud);

    Task<MetaRespuestaDto> EditarAsync(
        Guid usuarioId, Guid id, MetaSolicitudDto solicitud);

    Task<MetaRespuestaDto> RegistrarAporteAsync(
        Guid usuarioId, Guid id, AporteSolicitudDto solicitud);

    Task EliminarAsync(Guid usuarioId, Guid id);
}