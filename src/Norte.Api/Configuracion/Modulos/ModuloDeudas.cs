using Microsoft.Extensions.DependencyInjection.Extensions;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Servicios;
using Norte.DA;
using Norte.Flujo;
using Norte.Servicios;

namespace Norte.Api.Configuracion.Modulos;

/// <summary>
/// Deudas, pagos y la tarea en segundo plano de pagos recurrentes.
/// Responsable: Carlos. IReglaMontoPositivo ya la registra ModuloCategorias.
/// </summary>
public static class ModuloDeudas
{
    public static IServiceCollection AgregarModuloDeudas(this IServiceCollection servicios)
    {
        servicios.AddScoped<IDeudaDA, DeudaDA>();
        servicios.AddScoped<IDeudaFlujo, DeudaFlujo>();

        // Pagos recurrentes: la tarea (singleton) crea un scope por ciclo para usar estos dos.
        servicios.AddScoped<IPagoRecurrenteDA, PagoRecurrenteDA>();
        servicios.AddScoped<IProcesadorPagosRecurrentes, ProcesadorPagosRecurrentes>();
        servicios.AddHostedService<GeneradorPagosRecurrentesTarea>();

        // Reloj del sistema para calcular "hoy" en UTC (no se duplica si otro módulo ya lo puso).
        servicios.TryAddSingleton(TimeProvider.System);
        return servicios;
    }
}
