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

        return servicios;
    }
}