using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.Abstracciones.Modelo.Reportes;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

/// <summary>
/// Flujo de presupuestos con DA falsos en memoria y las reglas reales (son puras).
/// "Hoy" es el 26 de noviembre de 2026 salvo que la prueba diga otra cosa.
/// </summary>
public class PresupuestoFlujoPruebas
{
    private static readonly Guid Usuario = Guid.NewGuid();
    private static readonly Guid OtroUsuario = Guid.NewGuid();
    private static readonly PeriodoMensual Noviembre = PeriodoMensual.Crear(2026, 11);

    private readonly Categoria _comida = new() { Id = Guid.NewGuid(), Nombre = "Alimentación", Tipo = TipoMovimiento.Gasto };
    private readonly Categoria _transporte = new() { Id = Guid.NewGuid(), Nombre = "Transporte", Tipo = TipoMovimiento.Gasto };
    private readonly Categoria _ocio = new() { Id = Guid.NewGuid(), Nombre = "Ocio", Tipo = TipoMovimiento.Gasto };
    private readonly Categoria _salario = new() { Id = Guid.NewGuid(), Nombre = "Salario", Tipo = TipoMovimiento.Ingreso };

    private readonly PresupuestoDAFake _presupuestoDA = new();
    private readonly ReporteDAFake _reporteDA = new();
    private readonly CategoriaDAFake _categoriaDA;

    public PresupuestoFlujoPruebas()
    {
        _categoriaDA = new CategoriaDAFake(_comida, _transporte, _ocio, _salario);
        _reporteDA.Categorias.AddRange([_comida, _transporte, _ocio, _salario]);
    }

    private PresupuestoFlujo CrearFlujo(TimeProvider? reloj = null) => new(
        _presupuestoDA, _reporteDA, _categoriaDA,
        new ReglaResumenFinanciero(), new ReglaMontoPositivo(),
        reloj ?? new RelojFijo(2026, 11, 26));

    private Presupuesto AgregarPresupuesto(Guid usuarioId, Categoria categoria, decimal limite, PeriodoMensual? periodo = null)
    {
        var presupuesto = Presupuesto.Crear(usuarioId, categoria.Id, periodo ?? Noviembre, limite);
        _presupuestoDA.Presupuestos.Add(presupuesto);
        return presupuesto;
    }

    private void AgregarMovimiento(Guid usuarioId, Categoria categoria, TipoMovimiento tipo, decimal monto, DateOnly fecha) =>
        _reporteDA.Transacciones.Add(new Transaccion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            CategoriaId = categoria.Id,
            Tipo = tipo,
            Monto = monto,
            Fecha = fecha,
        });

    private void AgregarGasto(Guid usuarioId, Categoria categoria, decimal monto, DateOnly? fecha = null) =>
        AgregarMovimiento(usuarioId, categoria, TipoMovimiento.Gasto, monto, fecha ?? new DateOnly(2026, 11, 10));

    // ---------- ListarDelMesAsync: periodo ----------

    [Fact]
    public async Task ListarDelMesAsync_SinAnioNiMes_UsaElMesDelReloj()
    {
        AgregarPresupuesto(Usuario, _comida, 100m);
        AgregarPresupuesto(Usuario, _transporte, 100m, PeriodoMensual.Crear(2026, 10));

        var resultado = await CrearFlujo().ListarDelMesAsync(Usuario, null, null);

        var presupuesto = Assert.Single(resultado);
        Assert.Equal((_comida.Id, 2026, 11), (presupuesto.CategoriaId, presupuesto.Anio, presupuesto.Mes));
    }

    [Fact]
    public async Task ListarDelMesAsync_AnioYMesIndicados_UsaEsePeriodo()
    {
        AgregarPresupuesto(Usuario, _comida, 100m);
        AgregarPresupuesto(Usuario, _transporte, 100m, PeriodoMensual.Crear(2026, 10));

        var resultado = await CrearFlujo().ListarDelMesAsync(Usuario, 2026, 10);

        Assert.Equal(_transporte.Id, Assert.Single(resultado).CategoriaId);
    }

    [Theory]
    [InlineData(2026, null)]
    [InlineData(null, 11)]
    public async Task ListarDelMesAsync_SoloAnioOSoloMes_LanzaReglaNegocio(int? anio, int? mes)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().ListarDelMesAsync(Usuario, anio, mes));
    }

    [Fact]
    public async Task ListarDelMesAsync_NocheDel30DeNoviembreEnCostaRica_UsaDiciembrePorqueEnUtcYaEs1()
    {
        // 30/11 a las 8 p. m. en Costa Rica = 1/12 a las 2 a. m. en UTC: "hoy" se toma en UTC.
        var reloj = new RelojFijo(new DateTimeOffset(2026, 11, 30, 20, 0, 0, TimeSpan.FromHours(-6)));
        AgregarPresupuesto(Usuario, _comida, 100m);
        AgregarPresupuesto(Usuario, _transporte, 100m, PeriodoMensual.Crear(2026, 12));

        var resultado = await CrearFlujo(reloj).ListarDelMesAsync(Usuario, null, null);

        var presupuesto = Assert.Single(resultado);
        Assert.Equal((_transporte.Id, 2026, 12), (presupuesto.CategoriaId, presupuesto.Anio, presupuesto.Mes));
    }

    // ---------- ListarDelMesAsync: qué cuenta como gastado ----------

    [Fact]
    public async Task ListarDelMesAsync_PresupuestosYGastosDeOtroUsuario_NoCuentan()
    {
        AgregarPresupuesto(Usuario, _comida, 1000m);
        AgregarPresupuesto(OtroUsuario, _transporte, 1000m);
        AgregarGasto(Usuario, _comida, 200m);
        AgregarGasto(OtroUsuario, _comida, 5000m);

        var resultado = await CrearFlujo().ListarDelMesAsync(Usuario, null, null);

        var presupuesto = Assert.Single(resultado);
        Assert.Equal(_comida.Id, presupuesto.CategoriaId);
        Assert.Equal(200m, presupuesto.Gastado);
    }

    [Fact]
    public async Task ListarDelMesAsync_IngresosEnLaMismaCategoria_NoSumanAlGastado()
    {
        AgregarPresupuesto(Usuario, _comida, 1000m);
        AgregarGasto(Usuario, _comida, 150.50m);
        AgregarMovimiento(Usuario, _comida, TipoMovimiento.Ingreso, 900m, new DateOnly(2026, 11, 12));

        var presupuesto = Assert.Single(await CrearFlujo().ListarDelMesAsync(Usuario, null, null));

        Assert.Equal(150.50m, presupuesto.Gastado);
    }

    [Fact]
    public async Task ListarDelMesAsync_GastosDelUltimoDiaDelMesAnteriorYDelSiguiente_NoCuentan()
    {
        AgregarPresupuesto(Usuario, _comida, 1000m);
        AgregarGasto(Usuario, _comida, 500m, new DateOnly(2026, 10, 31));
        AgregarGasto(Usuario, _comida, 1m, new DateOnly(2026, 11, 1));
        AgregarGasto(Usuario, _comida, 2m, new DateOnly(2026, 11, 30));
        AgregarGasto(Usuario, _comida, 700m, new DateOnly(2026, 12, 1));

        var presupuesto = Assert.Single(await CrearFlujo().ListarDelMesAsync(Usuario, null, null));

        Assert.Equal(3m, presupuesto.Gastado);
    }

    [Fact]
    public async Task ListarDelMesAsync_GastosDeOtraCategoria_NoCuentan()
    {
        AgregarPresupuesto(Usuario, _comida, 1000m);
        AgregarGasto(Usuario, _comida, 100m);
        AgregarGasto(Usuario, _transporte, 400m);

        var presupuesto = Assert.Single(await CrearFlujo().ListarDelMesAsync(Usuario, null, null));

        Assert.Equal(100m, presupuesto.Gastado);
    }

    [Fact]
    public async Task ListarDelMesAsync_SinGastos_GastadoCeroYNormal()
    {
        AgregarPresupuesto(Usuario, _comida, 1000m);

        var presupuesto = Assert.Single(await CrearFlujo().ListarDelMesAsync(Usuario, null, null));

        Assert.Equal((0m, 0m, EstadoPresupuesto.Normal), (presupuesto.Gastado, presupuesto.PorcentajeUsado, presupuesto.Estado));
    }

    public static TheoryData<decimal, decimal, EstadoPresupuesto> CasosDeEstado => new()
    {
        { 79990m, 79.99m, EstadoPresupuesto.Normal },
        { 79995m, 80.00m, EstadoPresupuesto.CercaDelLimite },
        { 100000m, 100.00m, EstadoPresupuesto.CercaDelLimite },
        { 100000.01m, 100.00m, EstadoPresupuesto.Excedido },
        { 110000m, 110.00m, EstadoPresupuesto.Excedido },
    };

    [Theory]
    [MemberData(nameof(CasosDeEstado))]
    public async Task ListarDelMesAsync_SegunLoGastado_PorcentajeYEstadoVienenDeLaEntidad(
        decimal gastado, decimal porcentajeEsperado, EstadoPresupuesto estadoEsperado)
    {
        var entidad = AgregarPresupuesto(Usuario, _comida, 100000m);
        AgregarGasto(Usuario, _comida, gastado);

        var presupuesto = Assert.Single(await CrearFlujo().ListarDelMesAsync(Usuario, null, null));

        Assert.Equal(gastado, presupuesto.Gastado);
        Assert.Equal(porcentajeEsperado, presupuesto.PorcentajeUsado);
        Assert.Equal(estadoEsperado, presupuesto.Estado);
        Assert.Equal(entidad.PorcentajeUsado(gastado), presupuesto.PorcentajeUsado);
        Assert.Equal(entidad.CalcularEstado(gastado), presupuesto.Estado);
        Assert.Equal((entidad.Id, "Alimentación", 100000m), (presupuesto.Id, presupuesto.Categoria, presupuesto.MontoLimite));
    }

    [Fact]
    public async Task ListarDelMesAsync_VariosPresupuestos_OrdenaPorPorcentajeDescendenteYLuegoPorNombre()
    {
        AgregarPresupuesto(Usuario, _transporte, 100m); // 50 %
        AgregarPresupuesto(Usuario, _ocio, 100m);       // 50 %
        AgregarPresupuesto(Usuario, _comida, 100m);     // 90 %
        AgregarGasto(Usuario, _transporte, 50m);
        AgregarGasto(Usuario, _ocio, 50m);
        AgregarGasto(Usuario, _comida, 90m);

        var resultado = await CrearFlujo().ListarDelMesAsync(Usuario, null, null);

        Assert.Equal(["Alimentación", "Ocio", "Transporte"], resultado.Select(r => r.Categoria));
    }

    // ---------- DefinirAsync ----------

    [Fact]
    public async Task DefinirAsync_PrimeraVez_CreaElPresupuestoEnElMesActual()
    {
        var respuesta = await CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, null, null));

        var guardado = Assert.Single(_presupuestoDA.Presupuestos);
        Assert.Equal((Usuario, _comida.Id, 2026, 11, 500m),
            (guardado.UsuarioId, guardado.CategoriaId, guardado.Anio, guardado.Mes, guardado.MontoLimite));
        Assert.Equal(guardado.Id, respuesta.Id);
        Assert.Equal(0, _presupuestoDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task DefinirAsync_SegundaVezMismaCategoriaYMes_ActualizaElLimiteSinCrearOtro()
    {
        var flujo = CrearFlujo();
        var primera = await flujo.DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, 2026, 11));

        var segunda = await flujo.DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 750.25m, 2026, 11));

        var guardado = Assert.Single(_presupuestoDA.Presupuestos);
        Assert.Equal(750.25m, guardado.MontoLimite);
        Assert.Equal(primera.Id, segunda.Id);
        Assert.Equal(750.25m, segunda.MontoLimite);
        Assert.Equal(1, _presupuestoDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task DefinirAsync_MismaCategoriaOtroMes_CreaOtroPresupuesto()
    {
        var flujo = CrearFlujo();
        await flujo.DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, 2026, 11));

        await flujo.DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, 2026, 12));

        Assert.Equal(2, _presupuestoDA.Presupuestos.Count);
        Assert.Equal(0, _presupuestoDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task DefinirAsync_CategoriaDeIngreso_LanzaReglaNegocioYNoGuarda()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_salario.Id, 500m, null, null)));

        Assert.Empty(_presupuestoDA.Presupuestos);
    }

    [Fact]
    public async Task DefinirAsync_CategoriaInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(Guid.NewGuid(), 500m, null, null)));

        Assert.Empty(_presupuestoDA.Presupuestos);
    }

    public static TheoryData<decimal> MontosInvalidos => new() { 0m, -10m, 10.555m };

    [Theory]
    [MemberData(nameof(MontosInvalidos))]
    public async Task DefinirAsync_MontoCeroNegativoOConTresDecimales_LanzaReglaNegocioYNoGuarda(decimal monto)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, monto, null, null)));

        Assert.Empty(_presupuestoDA.Presupuestos);
    }

    [Fact]
    public async Task DefinirAsync_MontoInvalidoSobrePresupuestoExistente_NoCambiaElLimite()
    {
        var existente = AgregarPresupuesto(Usuario, _comida, 500m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 10.555m, null, null)));

        Assert.Equal(500m, existente.MontoLimite);
        Assert.Equal(0, _presupuestoDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task DefinirAsync_MontoLimiteNulo_LanzaReglaNegocio()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, null, null, null)));
    }

    [Fact]
    public async Task DefinirAsync_CategoriaIdNulo_LanzaReglaNegocio()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(null, 500m, null, null)));
    }

    [Theory]
    [InlineData(2026, null)]
    [InlineData(null, 11)]
    public async Task DefinirAsync_SoloAnioOSoloMes_LanzaReglaNegocio(int? anio, int? mes)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, anio, mes)));
    }

    [Fact]
    public async Task DefinirAsync_ConGastosDelMes_LaRespuestaTraeElGastadoDeEsaCategoriaEnEseMes()
    {
        AgregarGasto(Usuario, _comida, 300m);
        AgregarGasto(Usuario, _comida, 120.75m, new DateOnly(2026, 11, 30));
        AgregarGasto(Usuario, _comida, 999m, new DateOnly(2026, 10, 31));      // otro mes
        AgregarGasto(Usuario, _transporte, 50m);                                // otra categoría
        AgregarGasto(OtroUsuario, _comida, 5000m);                              // otro usuario
        AgregarMovimiento(Usuario, _comida, TipoMovimiento.Ingreso, 80m, new DateOnly(2026, 11, 15)); // ingreso

        var respuesta = await CrearFlujo().DefinirAsync(Usuario, new DefinirPresupuestoSolicitudDto(_comida.Id, 500m, 2026, 11));

        Assert.Equal(420.75m, respuesta.Gastado);
        Assert.Equal(84.15m, respuesta.PorcentajeUsado);
        Assert.Equal(EstadoPresupuesto.CercaDelLimite, respuesta.Estado);
        Assert.Equal(("Alimentación", 2026, 11), (respuesta.Categoria, respuesta.Anio, respuesta.Mes));
    }
}
