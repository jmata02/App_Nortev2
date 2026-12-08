using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Norte.Abstracciones.Servicios;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Servicios;

namespace Norte.Pruebas.Unitarias.Servicios;

public class GeneradorPagosRecurrentesTareaPruebas
{
    /// <summary>Procesador falso: guarda qué "hoy" recibió y en cuántos scopes distintos se creó.</summary>
    private sealed class ProcesadorFake : IProcesadorPagosRecurrentes
    {
        public static readonly List<DateOnly> DiasRecibidos = [];
        public static int Instancias;
        public static bool DebeFallar;

        public ProcesadorFake() => Interlocked.Increment(ref Instancias);

        public Task<int> GenerarPagosDelDiaAsync(DateOnly hoy, CancellationToken cancelacion)
        {
            if (DebeFallar)
                throw new InvalidOperationException("La base no responde.");
            lock (DiasRecibidos)
                DiasRecibidos.Add(hoy);
            return Task.FromResult(1);
        }
    }

    private static GeneradorPagosRecurrentesTarea NuevaTarea(TimeProvider reloj)
    {
        var servicios = new ServiceCollection();
        servicios.AddScoped<IProcesadorPagosRecurrentes, ProcesadorFake>();
        var proveedor = servicios.BuildServiceProvider();
        return new GeneradorPagosRecurrentesTarea(
            proveedor.GetRequiredService<IServiceScopeFactory>(), reloj,
            NullLogger<GeneradorPagosRecurrentesTarea>.Instance);
    }

    // Las tres situaciones van en una sola prueba porque el fake usa estado estático.
    [Fact]
    public async Task EjecutarCicloAsync_UsaHoyEnUtcUnScopePorCicloYNoSeCaeAnteErrores()
    {
        ProcesadorFake.DiasRecibidos.Clear();
        ProcesadorFake.Instancias = 0;
        ProcesadorFake.DebeFallar = false;

        // 3 de dic. a las 20:00 en Costa Rica (-06:00) ya es 4 de dic. en UTC.
        var tarea = NuevaTarea(new RelojFijo(new DateTimeOffset(2026, 12, 3, 20, 0, 0, TimeSpan.FromHours(-6))));

        await tarea.EjecutarCicloAsync(CancellationToken.None);
        await tarea.EjecutarCicloAsync(CancellationToken.None);

        Assert.Equal(new[] { new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 4) }, ProcesadorFake.DiasRecibidos);
        Assert.Equal(2, ProcesadorFake.Instancias); // un procesador (y un DbContext) nuevo por ciclo

        // Un error del procesador se registra y no sale de la tarea: el siguiente ciclo reintenta.
        ProcesadorFake.DebeFallar = true;
        try
        {
            await tarea.EjecutarCicloAsync(CancellationToken.None);
        }
        finally
        {
            ProcesadorFake.DebeFallar = false;
        }
    }
}
