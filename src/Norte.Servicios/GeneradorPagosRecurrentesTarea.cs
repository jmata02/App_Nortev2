using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Norte.Abstracciones.Servicios;

namespace Norte.Servicios;

/// <summary>
/// Paradigma concurrente: tarea en segundo plano que corre junto al API, sin que ninguna
/// solicitud la llame. Hace un ciclo al arrancar y luego uno cada hora con un PeriodicTimer.
/// Cada ciclo es idempotente (solo procesa lo vencido), así que repetirlo no duplica pagos.
/// </summary>
public class GeneradorPagosRecurrentesTarea : BackgroundService
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _fabricaScopes;
    private readonly TimeProvider _reloj;
    private readonly ILogger<GeneradorPagosRecurrentesTarea> _registro;

    public GeneradorPagosRecurrentesTarea(IServiceScopeFactory fabricaScopes, TimeProvider reloj,
        ILogger<GeneradorPagosRecurrentesTarea> registro)
    {
        _fabricaScopes = fabricaScopes;
        _reloj = reloj;
        _registro = registro;
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        // .NET 10 ya ejecuta ExecuteAsync en segundo plano; se deja explícito, por claridad, que el
        // primer ciclo no retrasa el arranque del API.
        await Task.Yield();
        try
        {
            await EjecutarCicloAsync(detener);

            using var temporizador = new PeriodicTimer(Intervalo, _reloj);
            while (await temporizador.WaitForNextTickAsync(detener))
                await EjecutarCicloAsync(detener);
        }
        catch (OperationCanceledException) when (detener.IsCancellationRequested)
        {
            // El API se está apagando: se sale sin error.
        }
    }

    /// <summary>Un ciclo: genera los pagos recurrentes de hoy (UTC). Un error se registra y no detiene la tarea.</summary>
    public async Task EjecutarCicloAsync(CancellationToken detener)
    {
        try
        {
            // La tarea vive todo el tiempo (singleton) y el DbContext es por solicitud: cada ciclo
            // crea su propio scope para tener DA y procesador nuevos.
            await using var scope = _fabricaScopes.CreateAsyncScope();
            var procesador = scope.ServiceProvider.GetRequiredService<IProcesadorPagosRecurrentes>();

            var hoy = DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime);
            var generados = await procesador.GenerarPagosDelDiaAsync(hoy, detener);
            _registro.LogInformation("Pagos recurrentes del {Hoy:yyyy-MM-dd}: {Generados} pagos automáticos generados.", hoy, generados);
        }
        catch (OperationCanceledException) when (detener.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            _registro.LogError(error, "Falló el ciclo de pagos recurrentes; se reintenta en el siguiente.");
        }
    }
}
