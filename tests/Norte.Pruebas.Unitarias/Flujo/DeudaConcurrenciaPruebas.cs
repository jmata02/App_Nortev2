using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

/// <summary>
/// Riesgo 6 de la propuesta (condiciones de carrera): varios pagos a la misma deuda llegan
/// exactamente al mismo tiempo. Paradigma concurrente: las solicitudes se lanzan juntas con
/// Task.WhenAll y la concurrencia optimista deja pasar solo una.
/// </summary>
public class DeudaConcurrenciaPruebas
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly DateOnly Hoy = new(2026, 12, 3);

    private static Deuda CopiaDeLaDeuda() =>
        Deuda.Crear(Ana, "Préstamo", TipoDeuda.Prestamo, 1000m, Hoy.AddDays(10), esRecurrente: false, categoriaId: CategoriasPrueba.Servicios.Id);

    private static DeudaFlujo NuevoFlujo(DeudaDASimultaneoFake da) =>
        new(da, CategoriasPrueba.Catalogo(), new ReglaMontoPositivo(), new RelojFijo(2026, 12, 3));

    [Fact]
    public async Task RegistrarPagoAsync_DosPagosSimultaneos_SeGuardaUnoYElOtroTerminaEnConflicto()
    {
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudesEsperadas: 2);
        var flujo = NuevoFlujo(da);
        var deudaId = Guid.NewGuid(); // el fake ignora el id: cada lectura crea una deuda equivalente de 1000

        // Los dos pagos salen a la vez; ninguno espera al otro.
        var resultados = await Task.WhenAll(
            Resultado(flujo.RegistrarPagoAsync(Ana, deudaId, new PagoSolicitudDto(300m, null))),
            Resultado(flujo.RegistrarPagoAsync(Ana, deudaId, new PagoSolicitudDto(500m, null))));

        Assert.Single(da.PagosGuardados);
        Assert.Single(resultados.OfType<ConflictoException>());
        var exito = Assert.Single(resultados.OfType<DeudaRespuestaDto>());
        // El saldo se descontó una sola vez: con el pago que sí se guardó.
        Assert.Equal(1000m - da.PagosGuardados[0].Monto, exito.MontoPendiente);
    }

    [Fact]
    public async Task RegistrarPagoAsync_CincoPagosSimultaneos_SoloUnoSeGuarda()
    {
        const int solicitudes = 5;
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudes);
        var flujo = NuevoFlujo(da);

        var resultados = await Task.WhenAll(Enumerable.Range(0, solicitudes)
            .Select(_ => Resultado(flujo.RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(100m, null)))));

        Assert.Single(da.PagosGuardados);
        Assert.Single(resultados.OfType<DeudaRespuestaDto>());
        Assert.Equal(solicitudes - 1, resultados.Count(r => r is ConflictoException));
    }

    [Fact]
    public async Task RegistrarPagoAsync_ReintentoDespuesDelConflicto_SeGuarda()
    {
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudesEsperadas: 2);
        var flujo = NuevoFlujo(da);
        await Task.WhenAll(
            Resultado(flujo.RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(100m, null))),
            Resultado(flujo.RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(100m, null))));

        // "Revise el saldo actual e intente de nuevo": el reintento lee la versión nueva y ya no choca.
        await flujo.RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(100m, null));

        Assert.Equal(2, da.PagosGuardados.Count);
    }

    [Fact]
    public async Task EditarAsync_EdicionYPagoSimultaneos_UnoSeGuardaYElOtroTerminaEnConflicto()
    {
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudesEsperadas: 2);
        var flujo = NuevoFlujo(da);
        // La web envía la versión que vio al abrir el formulario: la misma que leyó el pago.
        var edicion = new DeudaEdicionDto("Préstamo del carro", TipoDeuda.Prestamo,
            CategoriasPrueba.Servicios.Id, 1500m, Hoy.AddDays(30), false, Version: 0);

        // El usuario guarda la edición justo cuando llega un pago: salen a la vez con Task.WhenAll.
        var resultados = await Task.WhenAll(
            Resultado(flujo.EditarAsync(Ana, Guid.NewGuid(), edicion)),
            Resultado(flujo.RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(300m, null))));

        // Solo uno de los dos cambios llega a la base; el otro recibe 409 y no pisa al primero.
        Assert.Equal(1, da.CambiosGuardados.Count + da.PagosGuardados.Count);
        Assert.Single(resultados.OfType<ConflictoException>());
        Assert.Single(resultados.OfType<DeudaRespuestaDto>());
    }

    // Convierte la tarea en su resultado o en la excepción que lanzó, para comparar.
    private static async Task<object> Resultado(Task<DeudaRespuestaDto> tarea)
    {
        try
        {
            return await tarea;
        }
        catch (ConflictoException error)
        {
            return error;
        }
    }
}
