using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Presupuestos;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// Simula dos solicitudes que definen el mismo presupuesto al mismo tiempo:
/// ObtenerParaEditarAsync no responde hasta que todas preguntaron, así todas ven "no existe"
/// (la peor carrera posible). AgregarAsync se comporta como el índice único de PostgreSQL
/// (usuario, categoría, año, mes): el segundo choca y lanza ConflictoException.
/// </summary>
public class PresupuestoDASimultaneoFake : IPresupuestoDA
{
    private readonly int _solicitudesEsperadas;
    private readonly TaskCompletionSource _todasPreguntaron = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _candado = new();
    private int _preguntas;

    public List<Presupuesto> Presupuestos { get; } = [];

    public PresupuestoDASimultaneoFake(int solicitudesEsperadas)
    {
        _solicitudesEsperadas = solicitudesEsperadas;
    }

    public Task<IReadOnlyList<Presupuesto>> ListarDelMesAsync(Guid usuarioId, int anio, int mes)
    {
        lock (_candado)
            return Task.FromResult<IReadOnlyList<Presupuesto>>(
                Presupuestos.Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes).ToList());
    }

    public async Task<Presupuesto?> ObtenerParaEditarAsync(Guid usuarioId, Guid categoriaId, int anio, int mes)
    {
        Presupuesto? existente;
        lock (_candado)
        {
            existente = Presupuestos.FirstOrDefault(p =>
                p.UsuarioId == usuarioId && p.CategoriaId == categoriaId && p.Anio == anio && p.Mes == mes);
            if (++_preguntas == _solicitudesEsperadas)
                _todasPreguntaron.SetResult();
        }

        // Si las solicitudes no corrieran a la vez, esto se quedaría esperando: el límite de
        // tiempo hace que la prueba falle en vez de colgarse.
        await _todasPreguntaron.Task.WaitAsync(TimeSpan.FromSeconds(5));
        return existente;
    }

    public Task AgregarAsync(Presupuesto presupuesto)
    {
        lock (_candado)
        {
            if (Presupuestos.Any(p => p.UsuarioId == presupuesto.UsuarioId && p.CategoriaId == presupuesto.CategoriaId
                                      && p.Anio == presupuesto.Anio && p.Mes == presupuesto.Mes))
                throw new ConflictoException("Ya existe un presupuesto para esa categoría en ese mes.");
            Presupuestos.Add(presupuesto);
        }
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync() => Task.CompletedTask;
}
