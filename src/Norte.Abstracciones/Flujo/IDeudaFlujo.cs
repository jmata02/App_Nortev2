using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Abstracciones.Flujo;

public interface IDeudaFlujo
{
    Task<DeudaRespuestaDto> CrearAsync(Guid usuarioId, DeudaSolicitudDto solicitud);
    Task<IReadOnlyList<DeudaRespuestaDto>> ListarAsync(Guid usuarioId, bool activas);
    Task<IReadOnlyList<PagoRespuestaDto>> ListarPagosAsync(Guid usuarioId, Guid deudaId);
    Task<DeudaRespuestaDto> RegistrarPagoAsync(Guid usuarioId, Guid deudaId, PagoSolicitudDto solicitud);
    Task<DeudaRespuestaDto> EditarAsync(Guid usuarioId, Guid deudaId, DeudaEdicionDto solicitud);
    Task<DeudaRespuestaDto> DesactivarAsync(Guid usuarioId, Guid deudaId, VersionSolicitudDto solicitud);
    Task<DeudaRespuestaDto> ReactivarAsync(Guid usuarioId, Guid deudaId, VersionSolicitudDto solicitud);
}
