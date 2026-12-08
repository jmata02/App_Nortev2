using Norte.Abstracciones.DA;
using Norte.Abstracciones.Servicios;

namespace Norte.Servicios;

/// <summary>
/// Genera los pagos automáticos de las deudas recurrentes vencidas.
/// Paradigma concurrente: las deudas son independientes entre sí, así que se renuevan en
/// paralelo con Task.WhenAll (cada una con su propio contexto, ver PagoRecurrenteDA).
/// </summary>
public class ProcesadorPagosRecurrentes : IProcesadorPagosRecurrentes
{
    /// <summary>Cuántas deudas se renuevan a la vez, para no agotar las conexiones a la base.</summary>
    public const int MaximoEnParalelo = 8;

    private readonly IPagoRecurrenteDA _pagoRecurrenteDA;

    public ProcesadorPagosRecurrentes(IPagoRecurrenteDA pagoRecurrenteDA)
    {
        _pagoRecurrenteDA = pagoRecurrenteDA;
    }

    public async Task<int> GenerarPagosDelDiaAsync(DateOnly hoy, CancellationToken cancelacion)
    {
        var deudas = await _pagoRecurrenteDA.ListarPorRenovarAsync(hoy, cancelacion);

        // El semáforo deja entrar como máximo MaximoEnParalelo renovaciones al mismo tiempo.
        using var cupos = new SemaphoreSlim(MaximoEnParalelo);
        var tareas = deudas.Select(async deudaId =>
        {
            await cupos.WaitAsync(cancelacion);
            try
            {
                return await _pagoRecurrenteDA.RenovarAsync(deudaId, hoy, cancelacion);
            }
            finally
            {
                cupos.Release();
            }
        });

        // Todas las renovaciones salen a la vez y se espera a que terminen todas.
        var pagosPorDeuda = await Task.WhenAll(tareas);
        return pagosPorDeuda.Sum();
    }
}
