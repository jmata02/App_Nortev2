using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Reportes;

namespace Norte.Abstracciones.Modelo.Presupuestos;

/// <summary>
/// Límite mensual de gasto para una categoría. Módulo Presupuestos (Mauricio).
///
/// Paradigma orientado a objetos: los setters son privados y el presupuesto solo se crea con
/// <see cref="Crear"/> y solo cambia con <see cref="CambiarLimite"/>, que protegen la regla del
/// límite (mayor que cero y con máximo dos decimales): encapsulamiento. Además la entidad sabe calcular su propio estado
/// (<see cref="PorcentajeUsado"/>, <see cref="EstaExcedido"/>, <see cref="CalcularEstado"/>).
/// </summary>
public class Presupuesto
{
    /// <summary>Desde este porcentaje usado (inclusive) se avisa que va cerca del límite.</summary>
    public const decimal PorcentajeCercaDelLimite = 80m;

    private const int DecimalesPermitidos = 2;

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid CategoriaId { get; private set; }
    public int Anio { get; private set; }
    public int Mes { get; private set; }
    public decimal MontoLimite { get; private set; }

    /// <summary>Token de concurrencia optimista (columna xmin de PostgreSQL, riesgo 6).</summary>
    public uint Version { get; private set; }

    // EF Core usa este constructor para leer presupuestos de la base.
    private Presupuesto() { }

    /// <summary>Fábrica: crea el presupuesto de una categoría para un mes, validando el límite.</summary>
    public static Presupuesto Crear(Guid usuarioId, Guid categoriaId, PeriodoMensual periodo, decimal montoLimite)
    {
        ArgumentNullException.ThrowIfNull(periodo);
        ValidarLimite(montoLimite);

        return new Presupuesto
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            CategoriaId = categoriaId,
            Anio = periodo.Anio,
            Mes = periodo.Mes,
            MontoLimite = montoLimite
        };
    }

    public void CambiarLimite(decimal nuevoLimite)
    {
        ValidarLimite(nuevoLimite);
        MontoLimite = nuevoLimite;
    }

    /// <summary>Qué porcentaje del límite representa lo gastado, con 2 decimales.</summary>
    public decimal PorcentajeUsado(decimal gastado)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gastado);
        return Math.Round(gastado / MontoLimite * 100m, 2, MidpointRounding.AwayFromZero);
    }

    // Se compara el monto exacto, sin redondear: un céntimo de más ya es exceso.
    public bool EstaExcedido(decimal gastado) => gastado > MontoLimite;

    /// <summary>
    /// Excedido si se pasó del límite; cerca del límite desde el 80 % (llegar justo al 100 %
    /// todavía no es exceso); normal en otro caso.
    /// </summary>
    public EstadoPresupuesto CalcularEstado(decimal gastado)
    {
        if (EstaExcedido(gastado))
            return EstadoPresupuesto.Excedido;
        if (PorcentajeUsado(gastado) >= PorcentajeCercaDelLimite)
            return EstadoPresupuesto.CercaDelLimite;
        return EstadoPresupuesto.Normal;
    }

    // Dinero con céntimos como máximo (riesgo 3): 10.555 no es un límite válido.
    private static void ValidarLimite(decimal montoLimite)
    {
        if (montoLimite <= 0m || decimal.Round(montoLimite, DecimalesPermitidos) != montoLimite)
            throw new ReglaNegocioException("El límite del presupuesto debe ser mayor que cero y tener como máximo dos decimales.");
    }
}
