using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Metas;
using Norte.Abstracciones.Reglas;

namespace Norte.Flujo;

public class MetaAhorroFlujo : IMetaAhorroFlujo
{
    private readonly IMetaAhorroDA _metaDA;
    private readonly IReglaMontoPositivo _reglaMontoPositivo;

    public MetaAhorroFlujo(
        IMetaAhorroDA metaDA,
        IReglaMontoPositivo reglaMontoPositivo)
    {
        _metaDA = metaDA;
        _reglaMontoPositivo = reglaMontoPositivo;
    }

    public async Task<IReadOnlyList<MetaRespuestaDto>> ListarAsync(
        Guid usuarioId)
    {
        var metas = await _metaDA.ListarAsync(usuarioId);

        return metas
            .Select(CrearRespuesta)
            .ToList();
    }

    public async Task<MetaRespuestaDto> CrearAsync(
        Guid usuarioId, MetaSolicitudDto solicitud)
    {
        var datos = ValidarSolicitud(solicitud);

        var meta = MetaAhorro.Crear(
            usuarioId,
            datos.Nombre,
            datos.Monto,
            datos.Fecha);

        await _metaDA.AgregarAsync(meta);

        return CrearRespuesta(meta);
    }

    public async Task<MetaRespuestaDto> EditarAsync(
        Guid usuarioId, Guid id, MetaSolicitudDto solicitud)
    {
        var meta = await ObtenerMetaAsync(usuarioId, id);
        var datos = ValidarSolicitud(solicitud);

        meta.Editar(
            datos.Nombre,
            datos.Monto,
            datos.Fecha);

        await _metaDA.GuardarCambiosAsync();

        return CrearRespuesta(meta);
    }

    public async Task<MetaRespuestaDto> RegistrarAporteAsync(
        Guid usuarioId, Guid id, AporteSolicitudDto solicitud)
    {
        var meta = await ObtenerMetaAsync(usuarioId, id);

        var monto = solicitud.Monto
            ?? throw new ReglaNegocioException(
                "El monto del aporte es obligatorio.");

        var fecha = solicitud.Fecha
            ?? throw new ReglaNegocioException(
                "La fecha del aporte es obligatoria.");

        if (!_reglaMontoPositivo.EsValido(monto))
            throw new ReglaNegocioException(
                "El aporte debe ser mayor que cero y tener como máximo dos decimales.");

        var aporte = meta.RegistrarAporte(monto, fecha);

        await _metaDA.RegistrarAporteAsync(meta, aporte);

        return CrearRespuesta(meta);
    }

    public async Task EliminarAsync(Guid usuarioId, Guid id)
    {
        var meta = await ObtenerMetaAsync(usuarioId, id);

        await _metaDA.EliminarAsync(meta);
    }

    private async Task<MetaAhorro> ObtenerMetaAsync(
        Guid usuarioId, Guid id)
    {
        return await _metaDA.ObtenerParaEditarAsync(usuarioId, id)
            ?? throw new RecursoNoEncontradoException("la meta", id);
    }

    private (string Nombre, decimal Monto, DateOnly Fecha)
        ValidarSolicitud(MetaSolicitudDto solicitud)
    {
        var nombre = solicitud.Nombre
            ?? throw new ReglaNegocioException(
                "El nombre es obligatorio.");

        var monto = solicitud.MontoObjetivo
            ?? throw new ReglaNegocioException(
                "El monto objetivo es obligatorio.");

        var fecha = solicitud.FechaLimite
            ?? throw new ReglaNegocioException(
                "La fecha límite es obligatoria.");

        if (!_reglaMontoPositivo.EsValido(monto))
            throw new ReglaNegocioException(
                "El monto objetivo debe ser mayor que cero y tener como máximo dos decimales.");

        return (nombre, monto, fecha);
    }

    private static MetaRespuestaDto CrearRespuesta(MetaAhorro meta)
    {
        return new MetaRespuestaDto(
            meta.Id,
            meta.Nombre,
            meta.MontoObjetivo,
            meta.FechaLimite,
            meta.MontoAhorrado(),
            meta.PorcentajeAvance(),
            meta.EstaCompletada(),
            meta.Aportes
                .OrderByDescending(a => a.Fecha)
                .Select(a => new AporteRespuestaDto(
                    a.Id,
                    a.Monto,
                    a.Fecha))
                .ToList());
    }
}