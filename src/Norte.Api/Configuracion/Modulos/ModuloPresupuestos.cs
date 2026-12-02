using Microsoft.Extensions.DependencyInjection.Extensions;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.DA;
using Norte.Flujo;

namespace Norte.Api.Configuracion.Modulos;

/// <summary>
/// Límites mensuales por categoría y sus alertas.
/// Responsable: Mauricio. También usa IReporteDA e IReglaResumenFinanciero (ModuloReportes),
/// ICategoriaDA e IReglaMontoPositivo (ModuloCategorias).
/// </summary>
public static class ModuloPresupuestos
{
    public static IServiceCollection AgregarModuloPresupuestos(this IServiceCollection servicios)
    {
        servicios.AddScoped<IPresupuestoDA, PresupuestoDA>();
        servicios.AddScoped<IPresupuestoFlujo, PresupuestoFlujo>();

        // Reloj del sistema; TryAdd para no duplicarlo si ModuloReportes ya lo registró.
        servicios.TryAddSingleton(TimeProvider.System);
        return servicios;
    }
}
