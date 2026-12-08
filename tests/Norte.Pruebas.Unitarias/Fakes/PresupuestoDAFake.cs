using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Presupuestos;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// DA en memoria para el Flujo de presupuestos. Filtra por usuario igual que el DA real,
/// ObtenerParaEditarAsync devuelve la misma instancia (como EF con seguimiento de cambios) y
/// AgregarAsync se comporta como el índice único (usuario, categoría, año, mes).
/// </summary>
public class PresupuestoDAFake : IPresupuestoDA
{
    public List<Presupuesto> Presupuestos { get; }

    /// <summary>Cuántas veces el Flujo pidió guardar cambios de un presupuesto existente.</summary>
    public int GuardarCambiosLlamadas { get; private set; }

    public PresupuestoDAFake(params Presupuesto[] presupuestos)
    {
        Presupuestos = presupuestos.ToList();
    }

    public Task<IReadOnlyList<Presupuesto>> ListarDelMesAsync(Guid usuarioId, int anio, int mes) =>
        Task.FromResult<IReadOnlyList<Presupuesto>>(
            Presupuestos.Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes).ToList());

    public Task<Presupuesto?> ObtenerParaEditarAsync(Guid usuarioId, Guid categoriaId, int anio, int mes) =>
        Task.FromResult(Presupuestos.FirstOrDefault(p => MismaClave(p, usuarioId, categoriaId, anio, mes)));

    public Task AgregarAsync(Presupuesto presupuesto)
    {
        if (Presupuestos.Any(p => MismaClave(p, presupuesto.UsuarioId, presupuesto.CategoriaId, presupuesto.Anio, presupuesto.Mes)))
            throw new ConflictoException("Ya existe un presupuesto para esa categoría en ese mes.");
        Presupuestos.Add(presupuesto);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync()
    {
        GuardarCambiosLlamadas++;
        return Task.CompletedTask;
    }

    private static bool MismaClave(Presupuesto p, Guid usuarioId, Guid categoriaId, int anio, int mes) =>
        p.UsuarioId == usuarioId && p.CategoriaId == categoriaId && p.Anio == anio && p.Mes == mes;
}
