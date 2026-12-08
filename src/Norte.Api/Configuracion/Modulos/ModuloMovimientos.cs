using Microsoft.Extensions.DependencyInjection.Extensions;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.DA;
using Norte.Flujo;

namespace Norte.Api.Configuracion.Modulos;

/// <summary>
/// Ingresos y gastos del usuario.
/// Responsable: Jessica. Registre aquí sus DA, Reglas y Flujos, igual que en ModuloCategorias.
/// </summary>
public static class ModuloMovimientos
{
    public static IServiceCollection AgregarModuloMovimientos(
        this IServiceCollection servicios)
    {
        servicios.AddScoped<ITransaccionDA, TransaccionDA>();
        servicios.AddScoped<ITransaccionFlujo, TransaccionFlujo>();

        // TransaccionFlujo pide TimeProvider: el módulo lo registra él mismo para no depender
        // de que otro módulo lo haya hecho. TryAdd evita duplicarlo.
        servicios.TryAddSingleton(TimeProvider.System);

        return servicios;
    }
}