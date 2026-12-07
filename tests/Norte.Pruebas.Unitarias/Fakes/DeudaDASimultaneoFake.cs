using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// Simula pagos que llegan al mismo tiempo a la misma deuda, con la concurrencia optimista de
/// PostgreSQL (xmin):
/// - Cada lectura crea su propia deuda equivalente (mismos datos, otro Id), como dos
///   solicitudes que leen la misma fila con dos DbContext. El fake guarda la versión que vio
///   cada lectura y la reconoce por el DeudaId del pago.
/// - ObtenerParaModificarAsync no responde hasta que todas las solicitudes leyeron: todas ven la
///   misma versión (la peor carrera posible).
/// - GuardarPagoAsync y GuardarCambiosAsync hacen lo que el "WHERE xmin = versión leída": si
///   la versión cambió desde la lectura, lanzan ConflictoException igual que DeudaDA. Así se
///   puede probar un pago contra otro, o una edición contra un pago.
/// </summary>
public class DeudaDASimultaneoFake : IDeudaDA
{
    private readonly Func<Deuda> _leerCopia;
    private readonly int _solicitudesEsperadas;
    private readonly TaskCompletionSource _todasLeyeron = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Dictionary<Guid, int> _versionLeida = new();
    private readonly object _candado = new();
    private int _lecturas;
    private int _version;

    public List<PagoDeuda> PagosGuardados { get; } = [];
    public List<Deuda> CambiosGuardados { get; } = [];

    public DeudaDASimultaneoFake(Func<Deuda> leerCopia, int solicitudesEsperadas)
    {
        _leerCopia = leerCopia;
        _solicitudesEsperadas = solicitudesEsperadas;
    }

    public async Task<Deuda?> ObtenerParaModificarAsync(Guid usuarioId, Guid deudaId)
    {
        Deuda copia;
        lock (_candado)
        {
            copia = _leerCopia();
            _versionLeida[copia.Id] = _version;
            if (++_lecturas == _solicitudesEsperadas)
                _todasLeyeron.SetResult();
        }

        // Si el Flujo no corriera las solicitudes a la vez, esto se quedaría esperando: el
        // límite de tiempo hace que la prueba falle en vez de colgarse.
        await _todasLeyeron.Task.WaitAsync(TimeSpan.FromSeconds(5));
        return copia;
    }

    public Task GuardarPagoAsync(PagoDeuda pago)
    {
        lock (_candado)
        {
            if (_versionLeida[pago.DeudaId] != _version)
                throw new ConflictoException("La deuda cambió mientras se registraba el pago.");
            _version++;
            PagosGuardados.Add(pago);
        }
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(Deuda deuda)
    {
        lock (_candado)
        {
            if (_versionLeida[deuda.Id] != _version)
                throw new ConflictoException("La deuda cambió mientras se guardaba.");
            _version++;
            CambiosGuardados.Add(deuda);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId, bool activas) => throw new NotSupportedException();
    public Task AgregarAsync(Deuda deuda) => throw new NotSupportedException();
    public Task<IReadOnlyList<PagoDeuda>?> ListarPagosAsync(Guid usuarioId, Guid deudaId) => throw new NotSupportedException();
}
