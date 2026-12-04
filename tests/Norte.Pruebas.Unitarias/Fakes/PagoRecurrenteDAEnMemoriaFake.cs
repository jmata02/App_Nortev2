using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// Pagos recurrentes en memoria con deudas reales. A propósito lista TODAS las recurrentes
/// vencidas, también las inactivas (como si el filtro EsActiva del DA real fallara): así la
/// prueba demuestra que la entidad, por sí sola, no le genera cargos a una deuda en pausa.
/// </summary>
public class PagoRecurrenteDAEnMemoriaFake : IPagoRecurrenteDA
{
    private readonly List<Deuda> _deudas;

    public List<PagoDeuda> PagosGuardados { get; } = [];

    public PagoRecurrenteDAEnMemoriaFake(params Deuda[] deudas)
    {
        _deudas = deudas.ToList();
    }

    public Task<IReadOnlyList<Guid>> ListarPorRenovarAsync(DateOnly hoy, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Guid>>(_deudas
            .Where(d => d.EsRecurrente && d.FechaVencimiento <= hoy)
            .Select(d => d.Id)
            .ToList());

    public Task<int> RenovarAsync(Guid deudaId, DateOnly hoy, CancellationToken cancelacion)
    {
        var pagos = _deudas.Single(d => d.Id == deudaId).RenovarHasta(hoy);
        lock (PagosGuardados)
            PagosGuardados.AddRange(pagos);
        return Task.FromResult(pagos.Count);
    }
}
