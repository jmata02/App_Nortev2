using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>DA de deudas en memoria: las pruebas del Flujo no tocan la base de datos.</summary>
public class DeudaDAFake : IDeudaDA
{
    public List<Deuda> Deudas { get; } = new();
    public List<PagoDeuda> PagosGuardados { get; } = new();
    public List<Deuda> CambiosGuardados { get; } = new();

    public DeudaDAFake(params Deuda[] deudas)
    {
        Deudas.AddRange(deudas);
    }

    public Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId, bool activas) =>
        Task.FromResult<IReadOnlyList<Deuda>>(Deudas
            .Where(d => d.UsuarioId == usuarioId && d.EsActiva == activas)
            .OrderBy(d => d.FechaVencimiento)
            .ThenBy(d => d.Nombre)
            .ToList());

    public Task<Deuda?> ObtenerParaModificarAsync(Guid usuarioId, Guid deudaId) =>
        Task.FromResult(Deudas.FirstOrDefault(d => d.Id == deudaId && d.UsuarioId == usuarioId));

    // Como el DA real: null si la deuda no es del usuario; si no, sus pagos del más reciente al más
    // antiguo. El desempate por Id de los pagos del mismo día puede diferir del de PostgreSQL
    // (ordenan los uuid distinto); ninguna prueba depende de ese orden.
    public Task<IReadOnlyList<PagoDeuda>?> ListarPagosAsync(Guid usuarioId, Guid deudaId) =>
        Task.FromResult<IReadOnlyList<PagoDeuda>?>(
            Deudas.FirstOrDefault(d => d.Id == deudaId && d.UsuarioId == usuarioId)?.Pagos
                .OrderByDescending(p => p.Fecha)
                .ThenBy(p => p.Id)
                .ToList());

    public Task AgregarAsync(Deuda deuda)
    {
        Deudas.Add(deuda);
        return Task.CompletedTask;
    }

    public Task GuardarPagoAsync(PagoDeuda pago)
    {
        PagosGuardados.Add(pago);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(Deuda deuda)
    {
        CambiosGuardados.Add(deuda);
        return Task.CompletedTask;
    }
}
