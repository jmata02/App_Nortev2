using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.Abstracciones.Modelo.Reportes;
using Norte.Abstracciones.Reglas;

namespace Norte.Flujo;

/// <summary>
/// Casos de uso de los presupuestos. Reparte el trabajo entre dos paradigmas:
/// la regla funcional (IReglaResumenFinanciero) calcula cuánto se gastó por categoría, y la
/// entidad Presupuesto (orientada a objetos) decide con ese gasto su porcentaje y su estado.
/// </summary>
public class PresupuestoFlujo : IPresupuestoFlujo
{
    private const string MensajeLimiteInvalido = "El límite debe ser mayor que cero y tener como máximo dos decimales.";

    private readonly IPresupuestoDA _presupuestoDA;
    private readonly IReporteDA _reporteDA;
    private readonly ICategoriaDA _categoriaDA;
    private readonly IReglaResumenFinanciero _reglaResumen;
    private readonly IReglaMontoPositivo _reglaMontoPositivo;
    private readonly TimeProvider _reloj;

    public PresupuestoFlujo(
        IPresupuestoDA presupuestoDA,
        IReporteDA reporteDA,
        ICategoriaDA categoriaDA,
        IReglaResumenFinanciero reglaResumen,
        IReglaMontoPositivo reglaMontoPositivo,
        TimeProvider reloj)
    {
        _presupuestoDA = presupuestoDA;
        _reporteDA = reporteDA;
        _categoriaDA = categoriaDA;
        _reglaResumen = reglaResumen;
        _reglaMontoPositivo = reglaMontoPositivo;
        _reloj = reloj;
    }

    public async Task<IReadOnlyList<PresupuestoRespuestaDto>> ListarDelMesAsync(Guid usuarioId, int? anio, int? mes)
    {
        var periodo = ResolverPeriodo(anio, mes);

        // Paradigma concurrente: las tres consultas corren a la vez. Es seguro porque
        // PresupuestoDA usa el contexto de la solicitud y ReporteDA abre uno propio en cada
        // método: ningún DbContext se usa desde dos tareas al mismo tiempo.
        var presupuestosTarea = _presupuestoDA.ListarDelMesAsync(usuarioId, periodo.Anio, periodo.Mes);
        var transaccionesTarea = _reporteDA.ObtenerTransaccionesAsync(usuarioId, periodo.Inicio, periodo.Fin);
        var categoriasTarea = _reporteDA.ObtenerCategoriasAsync();
        await Task.WhenAll(presupuestosTarea, transaccionesTarea, categoriasTarea);

        var categorias = await categoriasTarea;
        var gastoPorCategoria = CalcularGastoPorCategoria(await transaccionesTarea, categorias, periodo);
        var nombres = categorias.ToDictionary(c => c.Id, c => c.Nombre);

        return (await presupuestosTarea)
            .Select(p => CrearRespuesta(
                p,
                nombres.GetValueOrDefault(p.CategoriaId, "Sin categoría"),
                gastoPorCategoria.GetValueOrDefault(p.CategoriaId, 0m)))
            .OrderByDescending(r => r.PorcentajeUsado)
            .ThenBy(r => r.Categoria)
            .ToList();
    }

    public async Task<PresupuestoRespuestaDto> DefinirAsync(Guid usuarioId, DefinirPresupuestoSolicitudDto solicitud)
    {
        var periodo = ResolverPeriodo(solicitud.Anio, solicitud.Mes);

        // [Required] ya lo garantiza en el API; esto cubre llamadas que no pasan por él.
        var montoLimite = solicitud.MontoLimite ?? throw new ReglaNegocioException("El límite es obligatorio.");
        var categoriaId = solicitud.CategoriaId ?? throw new ReglaNegocioException("La categoría es obligatoria.");

        if (!_reglaMontoPositivo.EsValido(montoLimite))
            throw new ReglaNegocioException(MensajeLimiteInvalido);

        var categoria = await _categoriaDA.ObtenerPorIdAsync(categoriaId)
            ?? throw new RecursoNoEncontradoException("la categoría", categoriaId);
        if (categoria.Tipo != TipoMovimiento.Gasto)
            throw new ReglaNegocioException("Solo se pueden presupuestar categorías de gasto.");

        // Si ya hay presupuesto para esa categoría y mes, se cambia su límite en vez de crear otro.
        var presupuesto = await _presupuestoDA.ObtenerParaEditarAsync(usuarioId, categoriaId, periodo.Anio, periodo.Mes);
        if (presupuesto is null)
        {
            presupuesto = Presupuesto.Crear(usuarioId, categoriaId, periodo, montoLimite);
            await _presupuestoDA.AgregarAsync(presupuesto);
        }
        else
        {
            presupuesto.CambiarLimite(montoLimite);
            await _presupuestoDA.GuardarCambiosAsync();
        }

        var transacciones = await _reporteDA.ObtenerTransaccionesAsync(usuarioId, periodo.Inicio, periodo.Fin);
        var gastoPorCategoria = CalcularGastoPorCategoria(transacciones, [categoria], periodo);

        return CrearRespuesta(presupuesto, categoria.Nombre, gastoPorCategoria.GetValueOrDefault(categoriaId, 0m));
    }

    // La regla funcional agrupa los gastos; aquí su lista solo se pasa a un diccionario
    // para buscar rápido el total de cada categoría.
    private Dictionary<Guid, decimal> CalcularGastoPorCategoria(
        IEnumerable<Transaccion> transacciones, IEnumerable<Categoria> categorias, PeriodoMensual periodo) =>
        _reglaResumen.CalcularGastoPorCategoria(transacciones, categorias, periodo)
            .ToDictionary(g => g.CategoriaId, g => g.Total);

    // La entidad decide el porcentaje y el estado (POO); el Flujo solo arma el DTO.
    private static PresupuestoRespuestaDto CrearRespuesta(Presupuesto presupuesto, string categoria, decimal gastado) =>
        new(
            presupuesto.Id,
            presupuesto.CategoriaId,
            categoria,
            presupuesto.Anio,
            presupuesto.Mes,
            presupuesto.MontoLimite,
            gastado,
            presupuesto.PorcentajeUsado(gastado),
            presupuesto.CalcularEstado(gastado));

    // Año y mes van juntos: sin ninguno se usa el mes actual; con uno solo es un error.
    private PeriodoMensual ResolverPeriodo(int? anio, int? mes) => (anio, mes) switch
    {
        (null, null) => PeriodoMensual.DeFecha(Hoy()),
        ({ } a, { } m) => PeriodoMensual.Crear(a, m),
        _ => throw new ReglaNegocioException("Indique el año y el mes juntos, o ninguno de los dos."),
    };

    private DateOnly Hoy() => DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime);
}
