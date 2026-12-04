using Microsoft.Extensions.DependencyInjection.Extensions;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.DA;
using Norte.Flujo;

namespace Norte.Api.Configuracion.Modulos;

/// <summary>
/// Deudas, pagos y la tarea en segundo plano de pagos recurrentes (AddHostedService).
/// Responsable: Carlos. IReglaMontoPositivo ya la registra ModuloCategorias.
/// </summary>
public static class ModuloDeudas
{
    public static IServiceCollection AgregarModuloDeudas(this IServiceCollection servicios)
    {
        servicios.AddScoped<IDeudaDA, DeudaDA>();
        servicios.AddScoped<IDeudaFlujo, DeudaFlujo>();

        // Reloj del sistema para calcular "hoy" en UTC (no se duplica si otro módulo ya lo puso).
        servicios.TryAddSingleton(TimeProvider.System);
        return servicios;
    }
}
