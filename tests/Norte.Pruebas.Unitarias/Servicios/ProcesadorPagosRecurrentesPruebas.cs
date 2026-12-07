using Norte.Abstracciones.Modelo.Deudas;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Servicios;

namespace Norte.Pruebas.Unitarias.Servicios;

public class ProcesadorPagosRecurrentesPruebas
{
    private static readonly DateOnly Hoy = new(2026, 12, 4);

    [Fact]
    public async Task GenerarPagosDelDiaAsync_SumaLosPagosDeTodasLasDeudas()
    {
        var da = new PagoRecurrenteDAParaleloFake(cantidadDeudas: 4, pagosPorDeuda: 2);

        var generados = await new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, CancellationToken.None);

        Assert.Equal(8, generados);
        Assert.Equal(4, da.Renovadas.Distinct().Count());
        Assert.Equal(Hoy, da.HoyRecibido);
    }

    [Fact]
    public async Task GenerarPagosDelDiaAsync_SinDeudasVencidas_DevuelveCero()
    {
        var da = new PagoRecurrenteDAParaleloFake(cantidadDeudas: 0);

        Assert.Equal(0, await new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, CancellationToken.None));
    }

    [Fact]
    public async Task GenerarPagosDelDiaAsync_RenuevaLasDeudasEnParalelo()
    {
        // Ninguna renovación termina hasta que las 3 empezaron: solo pasa si van a la vez.
        var da = new PagoRecurrenteDAParaleloFake(cantidadDeudas: 3, esperarA: 3);

        var generados = await new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, CancellationToken.None);

        Assert.Equal(3, generados);
        Assert.Equal(3, da.MaximoEnCurso);
    }

    [Fact]
    public async Task GenerarPagosDelDiaAsync_MuchasDeudas_NuncaPasaDelMaximoEnParalelo()
    {
        var maximo = ProcesadorPagosRecurrentes.MaximoEnParalelo;
        var da = new PagoRecurrenteDAParaleloFake(cantidadDeudas: maximo * 3, esperarA: maximo);

        var generados = await new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, CancellationToken.None);

        Assert.Equal(maximo * 3, generados);
        Assert.Equal(maximo, da.MaximoEnCurso);
    }

    [Fact]
    public async Task GenerarPagosDelDiaAsync_Cancelado_LanzaOperacionCancelada()
    {
        var da = new PagoRecurrenteDAParaleloFake(cantidadDeudas: 3, esperarA: 99);
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, cancelacion.Token));
    }

    [Fact]
    public async Task GenerarPagosDelDiaAsync_IgnoraLasDeudasInactivas()
    {
        var activa = Deuda.Crear(Guid.NewGuid(), "Streaming", TipoDeuda.Suscripcion, 8000m, new DateOnly(2026, 11, 20),
            esRecurrente: true, categoriaId: CategoriasPrueba.Servicios.Id);
        var enPausa = Deuda.Crear(Guid.NewGuid(), "Gimnasio", TipoDeuda.Suscripcion, 20000m, new DateOnly(2026, 11, 20),
            esRecurrente: true, categoriaId: CategoriasPrueba.Servicios.Id);
        enPausa.Desactivar();
        var da = new PagoRecurrenteDAEnMemoriaFake(activa, enPausa);

        var generados = await new ProcesadorPagosRecurrentes(da).GenerarPagosDelDiaAsync(Hoy, CancellationToken.None);

        Assert.Equal(1, generados);
        Assert.All(da.PagosGuardados, p => Assert.Equal(activa.Id, p.DeudaId));
        Assert.Empty(enPausa.Pagos);
        Assert.Equal(new DateOnly(2026, 11, 20), enPausa.FechaVencimiento);
    }
}
