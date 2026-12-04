using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Api.Controllers;
using Norte.Api.Filtros;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Api;

/// <summary>
/// Riesgo 6 de la propuesta (condiciones de carrera), de punta a punta sin base de datos: dos
/// pagos a la misma deuda llegan al mismo tiempo al controller. Igual que
/// AutenticacionConcurrenciaPruebas, las solicitudes se lanzan juntas con Task.WhenAll; aquí
/// además cada resultado pasa por ExcepcionesFiltro para ver el código HTTP que recibe el cliente.
/// </summary>
public class DeudasConcurrenciaPruebas
{
    private static readonly Guid Ana = Guid.NewGuid();

    private static Deuda CopiaDeLaDeuda() =>
        Deuda.Crear(Ana, "Préstamo", TipoDeuda.Prestamo, 1000m, new DateOnly(2026, 12, 20), esRecurrente: false, categoriaId: CategoriasPrueba.Servicios.Id);

    private static DeudasController NuevoController(DeudaDASimultaneoFake da) =>
        new(new DeudaFlujo(da, CategoriasPrueba.Catalogo(), new ReglaMontoPositivo(), new RelojFijo(2026, 12, 4)), new UsuarioActualFake(Ana));

    [Fact]
    public async Task RegistrarPago_DosPagosSimultaneos_UnoRecibe201YElOtro409()
    {
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudesEsperadas: 2);
        var controller = NuevoController(da);
        var deudaId = Guid.NewGuid();

        // Los dos pagos salen a la vez; ninguno espera al otro.
        var codigos = await Task.WhenAll(
            CodigoHttp(controller.RegistrarPagoAsync(deudaId, new PagoSolicitudDto(300m, null))),
            CodigoHttp(controller.RegistrarPagoAsync(deudaId, new PagoSolicitudDto(500m, null))));

        Assert.Equal(new[] { 201, 409 }, codigos.Order());
        Assert.Single(da.PagosGuardados);
    }

    [Fact]
    public async Task RegistrarPago_CincoPagosSimultaneos_UnSolo201YCuatro409()
    {
        const int solicitudes = 5;
        var da = new DeudaDASimultaneoFake(CopiaDeLaDeuda, solicitudes);
        var controller = NuevoController(da);

        var codigos = await Task.WhenAll(Enumerable.Range(0, solicitudes)
            .Select(_ => CodigoHttp(controller.RegistrarPagoAsync(Guid.NewGuid(), new PagoSolicitudDto(100m, null)))));

        Assert.Single(codigos, c => c == 201);
        Assert.Equal(solicitudes - 1, codigos.Count(c => c == 409));
    }

    [Fact]
    public void Filtro_ExcepcionDeConcurrenciaDeEF_Responde409()
    {
        // Lo que lanzaría EF si el "WHERE xmin" no actualiza ninguna fila y nadie lo traduce:
        // el filtro también lo convierte en 409, como red de seguridad.
        var resultado = AplicarFiltro(new DbUpdateConcurrencyException("0 filas afectadas"));

        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ObjectResult>(resultado).StatusCode);
    }

    // Ejecuta la acción como lo haría ASP.NET Core: si responde, devuelve su código; si lanza,
    // pasa la excepción por ExcepcionesFiltro y devuelve el código que este decide.
    private static async Task<int> CodigoHttp(Task<IActionResult> accion)
    {
        try
        {
            var respuesta = await accion;
            return Assert.IsType<ObjectResult>(respuesta).StatusCode ?? StatusCodes.Status200OK;
        }
        catch (Exception error)
        {
            return Assert.IsType<ObjectResult>(AplicarFiltro(error)).StatusCode
                ?? throw new InvalidOperationException("El filtro no asignó código.");
        }
    }

    private static IActionResult? AplicarFiltro(Exception error)
    {
        var accion = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var contexto = new ExceptionContext(accion, new List<IFilterMetadata>()) { Exception = error };

        new ExcepcionesFiltro().OnException(contexto);

        Assert.True(contexto.ExceptionHandled, $"El filtro no manejó {error.GetType().Name}.");
        return contexto.Result;
    }
}
