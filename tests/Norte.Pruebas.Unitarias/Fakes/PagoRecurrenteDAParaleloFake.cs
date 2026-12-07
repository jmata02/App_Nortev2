using Norte.Abstracciones.DA;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// DA de pagos recurrentes en memoria que mide el paralelismo: cuenta cuántas renovaciones
/// están en curso al mismo tiempo y guarda el máximo. Opcionalmente, ninguna renovación termina
/// hasta que <c>esperarA</c> renovaciones empezaron: si el procesador las hiciera una por una,
/// la prueba falla por tiempo en vez de colgarse.
/// </summary>
public class PagoRecurrenteDAParaleloFake : IPagoRecurrenteDA
{
    private readonly IReadOnlyList<Guid> _deudas;
    private readonly int _pagosPorDeuda;
    private readonly int _esperarA;
    private readonly TaskCompletionSource _suficientesEmpezaron = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _candado = new();
    private int _empezadas;
    private int _enCurso;

    public int MaximoEnCurso { get; private set; }
    public DateOnly? HoyRecibido { get; private set; }
    public List<Guid> Renovadas { get; } = [];

    public PagoRecurrenteDAParaleloFake(int cantidadDeudas, int pagosPorDeuda = 1, int esperarA = 1)
    {
        _deudas = Enumerable.Range(0, cantidadDeudas).Select(_ => Guid.NewGuid()).ToList();
        _pagosPorDeuda = pagosPorDeuda;
        _esperarA = esperarA;
    }

    public Task<IReadOnlyList<Guid>> ListarPorRenovarAsync(DateOnly hoy, CancellationToken cancelacion)
    {
        HoyRecibido = hoy;
        return Task.FromResult(_deudas);
    }

    public async Task<int> RenovarAsync(Guid deudaId, DateOnly hoy, CancellationToken cancelacion)
    {
        lock (_candado)
        {
            _enCurso++;
            MaximoEnCurso = Math.Max(MaximoEnCurso, _enCurso);
            if (++_empezadas == _esperarA)
                _suficientesEmpezaron.SetResult();
        }

        await _suficientesEmpezaron.Task.WaitAsync(TimeSpan.FromSeconds(5), cancelacion);
        await Task.Delay(10, cancelacion); // da tiempo a que otras renovaciones se crucen

        lock (_candado)
        {
            _enCurso--;
            Renovadas.Add(deudaId);
        }
        return _pagosPorDeuda;
    }
}
