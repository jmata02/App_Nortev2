using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Metas;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// DA en memoria para el Flujo de metas. Filtra por usuario igual que el DA real y
/// ObtenerParaEditarAsync devuelve la misma instancia (como EF con seguimiento de cambios).
/// </summary>
public class MetaAhorroDAFake : IMetaAhorroDA
{
    public List<MetaAhorro> Metas { get; }

    /// <summary>Aportes que el Flujo pidió persistir, en orden.</summary>
    public List<AporteMeta> AportesRegistrados { get; } = new();

    public int GuardarCambiosLlamadas { get; private set; }

    public MetaAhorroDAFake(params MetaAhorro[] metas)
    {
        Metas = metas.ToList();
    }

    public Task<IReadOnlyList<MetaAhorro>> ListarAsync(Guid usuarioId) =>
        Task.FromResult<IReadOnlyList<MetaAhorro>>(
            Metas.Where(m => m.UsuarioId == usuarioId).OrderBy(m => m.FechaLimite).ToList());

    public Task<MetaAhorro?> ObtenerParaEditarAsync(Guid usuarioId, Guid id) =>
        Task.FromResult(Metas.FirstOrDefault(m => m.UsuarioId == usuarioId && m.Id == id));

    public Task AgregarAsync(MetaAhorro meta)
    {
        Metas.Add(meta);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync()
    {
        GuardarCambiosLlamadas++;
        return Task.CompletedTask;
    }

    public Task RegistrarAporteAsync(MetaAhorro meta, AporteMeta aporte)
    {
        AportesRegistrados.Add(aporte);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(MetaAhorro meta)
    {
        Metas.Remove(meta);
        return Task.CompletedTask;
    }
}
