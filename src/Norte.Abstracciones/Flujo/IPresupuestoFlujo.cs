using Norte.Abstracciones.Modelo.Presupuestos;

namespace Norte.Abstracciones.Flujo;

public interface IPresupuestoFlujo
{
    /// <summary>Sin año y mes, usa el mes actual.</summary>
    Task<IReadOnlyList<PresupuestoRespuestaDto>> ListarDelMesAsync(Guid usuarioId, int? anio, int? mes);

    /// <summary>Crea el presupuesto de la categoría en el mes o, si ya existe, cambia su límite.</summary>
    Task<PresupuestoRespuestaDto> DefinirAsync(Guid usuarioId, DefinirPresupuestoSolicitudDto solicitud);
}
