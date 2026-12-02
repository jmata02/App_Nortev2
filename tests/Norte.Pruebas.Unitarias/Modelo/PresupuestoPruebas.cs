using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.Abstracciones.Modelo.Reportes;

namespace Norte.Pruebas.Unitarias.Modelo;

/// <summary>
/// Entidad Presupuesto (POO): protege la regla del límite positivo y calcula su porcentaje y
/// estado. Riesgo 3 (dinero): los montos van como decimal y el redondeo es AwayFromZero.
/// </summary>
public class PresupuestoPruebas
{
    private static readonly PeriodoMensual Noviembre = PeriodoMensual.Crear(2026, 11);

    private static Presupuesto ConLimite(decimal limite) =>
        Presupuesto.Crear(Guid.NewGuid(), Guid.NewGuid(), Noviembre, limite);

    public static TheoryData<decimal> LimitesInvalidos => new() { 0m, -0.01m, -500m };

    public static TheoryData<decimal> LimitesConMasDeDosDecimales => new() { 10.555m, 0.001m, 150000.999m };

    [Theory]
    [MemberData(nameof(LimitesConMasDeDosDecimales))]
    public void Crear_LimiteConMasDeDosDecimales_LanzaReglaNegocio(decimal limite)
    {
        Assert.Throws<ReglaNegocioException>(() => Presupuesto.Crear(Guid.NewGuid(), Guid.NewGuid(), Noviembre, limite));
    }

    [Theory]
    [MemberData(nameof(LimitesConMasDeDosDecimales))]
    public void CambiarLimite_LimiteConMasDeDosDecimales_LanzaReglaNegocioYNoCambiaElLimite(decimal limite)
    {
        var presupuesto = ConLimite(50000m);

        Assert.Throws<ReglaNegocioException>(() => presupuesto.CambiarLimite(limite));
        Assert.Equal(50000m, presupuesto.MontoLimite);
    }

    [Fact]
    public void Crear_LimiteConDosDecimalesOCeroFinales_SeAcepta()
    {
        Assert.Equal(10.55m, ConLimite(10.55m).MontoLimite);
        Assert.Equal(10.500m, ConLimite(10.500m).MontoLimite);
    }

    [Theory]
    [MemberData(nameof(LimitesInvalidos))]
    public void Crear_LimiteCeroONegativo_LanzaReglaNegocio(decimal limite)
    {
        Assert.Throws<ReglaNegocioException>(() => Presupuesto.Crear(Guid.NewGuid(), Guid.NewGuid(), Noviembre, limite));
    }

    [Theory]
    [MemberData(nameof(LimitesInvalidos))]
    public void CambiarLimite_LimiteCeroONegativo_LanzaReglaNegocioYNoCambiaElLimite(decimal limite)
    {
        var presupuesto = ConLimite(500m);

        Assert.Throws<ReglaNegocioException>(() => presupuesto.CambiarLimite(limite));

        Assert.Equal(500m, presupuesto.MontoLimite);
    }

    [Fact]
    public void CambiarLimite_LimiteValido_CambiaElLimite()
    {
        var presupuesto = ConLimite(500m);

        presupuesto.CambiarLimite(750.25m);

        Assert.Equal(750.25m, presupuesto.MontoLimite);
    }

    [Fact]
    public void Crear_DatosValidos_TomaAnioYMesDelPeriodoYGeneraIdDistinto()
    {
        var usuario = Guid.NewGuid();
        var categoria = Guid.NewGuid();

        var primero = Presupuesto.Crear(usuario, categoria, Noviembre, 100m);
        var segundo = Presupuesto.Crear(usuario, categoria, Noviembre, 100m);

        Assert.Equal((usuario, categoria, 2026, 11, 100m),
            (primero.UsuarioId, primero.CategoriaId, primero.Anio, primero.Mes, primero.MontoLimite));
        Assert.NotEqual(Guid.Empty, primero.Id);
        Assert.NotEqual(primero.Id, segundo.Id);
    }

    [Fact]
    public void Crear_PeriodoNulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => Presupuesto.Crear(Guid.NewGuid(), Guid.NewGuid(), null!, 100m));
    }

    [Fact]
    public void CalcularEstado_SinGasto_CeroPorCientoYNormal()
    {
        var presupuesto = ConLimite(100000m);

        Assert.Equal(0m, presupuesto.PorcentajeUsado(0m));
        Assert.Equal(EstadoPresupuesto.Normal, presupuesto.CalcularEstado(0m));
        Assert.False(presupuesto.EstaExcedido(0m));
    }

    public static TheoryData<decimal, decimal, decimal> CasosDeRedondeo => new()
    {
        { 400m, 0.02m, 0.01m },          // 0.005 → 0.01 (el redondeo bancario daría 0.00)
        { 150000m, 50000m, 33.33m },     // 33.333... → 33.33
        { 150000m, 100000m, 66.67m },    // 66.666... → 66.67
        { 800m, 1m, 0.13m },             // 0.125 → 0.13 (bancario daría 0.12)
    };

    [Theory]
    [MemberData(nameof(CasosDeRedondeo))]
    public void PorcentajeUsado_PuntoMedioYPeriodicos_RedondeaADosDecimalesAlejandoseDelCero(
        decimal limite, decimal gastado, decimal esperado)
    {
        Assert.Equal(esperado, ConLimite(limite).PorcentajeUsado(gastado));
    }

    public static TheoryData<decimal, decimal, EstadoPresupuesto, bool> CasosDeBorde => new()
    {
        { 79990m, 79.99m, EstadoPresupuesto.Normal, false },
        { 79995m, 80.00m, EstadoPresupuesto.CercaDelLimite, false },   // 79.995 se redondea a 80.00
        { 80000m, 80.00m, EstadoPresupuesto.CercaDelLimite, false },
        { 99999.99m, 100.00m, EstadoPresupuesto.CercaDelLimite, false },
        { 100000m, 100.00m, EstadoPresupuesto.CercaDelLimite, false }, // llegar justo al límite no es exceso
        { 100000.01m, 100.00m, EstadoPresupuesto.Excedido, true },     // un céntimo de más sí
        { 110000m, 110.00m, EstadoPresupuesto.Excedido, true },
    };

    [Theory]
    [MemberData(nameof(CasosDeBorde))]
    public void CalcularEstado_BordesDel80YDel100PorCiento_DevuelveEstadoYPorcentajeEsperados(
        decimal gastado, decimal porcentajeEsperado, EstadoPresupuesto estadoEsperado, bool excedidoEsperado)
    {
        var presupuesto = ConLimite(100000m);

        Assert.Equal(porcentajeEsperado, presupuesto.PorcentajeUsado(gastado));
        Assert.Equal(estadoEsperado, presupuesto.CalcularEstado(gastado));
        Assert.Equal(excedidoEsperado, presupuesto.EstaExcedido(gastado));
    }

    [Fact]
    public void PorcentajeUsado_GastadoNegativo_LanzaArgumentOutOfRange()
    {
        var presupuesto = ConLimite(100m);

        Assert.Throws<ArgumentOutOfRangeException>(() => presupuesto.PorcentajeUsado(-0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => presupuesto.CalcularEstado(-0.01m));
    }
}
