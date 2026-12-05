using Norte.Abstracciones.Modelo.Metas;

namespace Norte.Abstracciones.DA;

public interface IMetaAhorroDA
{
    Task<IReadOnlyList<MetaAhorro>> ListarAsync(Guid usuarioId);

    Task<MetaAhorro?> ObtenerParaEditarAsync(
        Guid usuarioId, Guid id);

    Task AgregarAsync(MetaAhorro meta);

    Task GuardarCambiosAsync();

    Task RegistrarAporteAsync(
        MetaAhorro meta, AporteMeta aporte);

    Task EliminarAsync(MetaAhorro meta);
}