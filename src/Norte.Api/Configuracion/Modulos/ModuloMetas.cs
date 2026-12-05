using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.DA;
using Norte.Flujo;

namespace Norte.Api.Configuracion.Modulos;

/// <summary>
/// Metas de ahorro y sus aportes.
/// Responsable: Jessica. Registre aquí sus DA, Reglas y Flujos, igual que en ModuloCategorias.
/// </summary>

public static class ModuloMetas
{
    public static IServiceCollection AgregarModuloMetas(
        this IServiceCollection servicios)
    {
        servicios.AddScoped<IMetaAhorroDA, MetaAhorroDA>();
        servicios.AddScoped<IMetaAhorroFlujo, MetaAhorroFlujo>();

        return servicios;
    }
}
