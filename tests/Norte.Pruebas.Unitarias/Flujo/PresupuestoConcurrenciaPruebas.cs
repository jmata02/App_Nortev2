using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

/// <summary>
/// Riesgo 6 de la propuesta (condiciones de carrera): dos solicitudes definen el presupuesto
/// de la misma categoría y mes exactamente al mismo tiempo.
/// </summary>
public class PresupuestoConcurrenciaPruebas
{
    [Fact]
    public async Task DefinirAsync_DosSolicitudesSimultaneasMismaCategoriaYMes_SeGuardaUnoYElOtroTerminaEnConflicto()
    {
        var usuario = Guid.NewGuid();
        var comida = new Categoria { Id = Guid.NewGuid(), Nombre = "Alimentación", Tipo = TipoMovimiento.Gasto };
        var presupuestoDA = new PresupuestoDASimultaneoFake(solicitudesEsperadas: 2);
        var flujo = new PresupuestoFlujo(
            presupuestoDA, new ReporteDAFake(), new CategoriaDAFake(comida),
            new ReglaResumenFinanciero(), new ReglaMontoPositivo(), new RelojFijo(2026, 11, 26));

        // Las dos solicitudes salen a la vez; ninguna espera a la otra.
        var primera = flujo.DefinirAsync(usuario, new DefinirPresupuestoSolicitudDto(comida.Id, 500m, 2026, 11));
        var segunda = flujo.DefinirAsync(usuario, new DefinirPresupuestoSolicitudDto(comida.Id, 800m, 2026, 11));
        var resultados = await Task.WhenAll(Resultado(primera), Resultado(segunda));

        Assert.Single(presupuestoDA.Presupuestos);
        Assert.Equal(1, resultados.Count(r => r is PresupuestoRespuestaDto));
        Assert.Equal(1, resultados.Count(r => r is ConflictoException));
    }

    // Convierte la tarea en su resultado o en la excepción que lanzó, para comparar las dos.
    private static async Task<object> Resultado(Task<PresupuestoRespuestaDto> tarea)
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
