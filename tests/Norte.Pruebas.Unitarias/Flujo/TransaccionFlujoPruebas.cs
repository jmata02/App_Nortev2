using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

/// <summary>
/// Flujo de movimientos con DA falsos en memoria y la regla de monto real (es pura).
/// "Hoy" es el 26 de noviembre de 2026 (RelojFijo).
/// </summary>
public class TransaccionFlujoPruebas
{
    private static readonly Guid Usuario = Guid.NewGuid();
    private static readonly Guid OtroUsuario = Guid.NewGuid();
    private static readonly DateOnly Fecha10Nov = new(2026, 11, 10);

    private readonly Categoria _comida = new() { Id = Guid.NewGuid(), Nombre = "Alimentación", Tipo = TipoMovimiento.Gasto };
    private readonly Categoria _transporte = new() { Id = Guid.NewGuid(), Nombre = "Transporte", Tipo = TipoMovimiento.Gasto };
    private readonly Categoria _salario = new() { Id = Guid.NewGuid(), Nombre = "Salario", Tipo = TipoMovimiento.Ingreso };

    private readonly TransaccionDAFake _transaccionDA = new();
    private readonly CategoriaDAFake _categoriaDA;
    private readonly RelojFijo _reloj = new(2026, 11, 26);

    public TransaccionFlujoPruebas()
    {
        _categoriaDA = new CategoriaDAFake(_comida, _transporte, _salario);
    }

    private TransaccionFlujo CrearFlujo() => new(
        _transaccionDA, _categoriaDA, new ReglaMontoPositivo(), _reloj);

    private Transaccion AgregarMovimiento(
        Guid usuarioId, Categoria categoria, decimal monto, DateOnly? fecha = null, string? descripcion = null)
    {
        var transaccion = Transaccion.Crear(
            usuarioId, categoria.Id, categoria.Tipo, monto, fecha ?? Fecha10Nov, descripcion, DateTime.UtcNow);
        _transaccionDA.Transacciones.Add(transaccion);
        return transaccion;
    }

    private static MovimientoSolicitudDto Solicitud(
        Categoria categoria, decimal monto, DateOnly? fecha = null, string? descripcion = "Almuerzo") =>
        new(categoria.Id, categoria.Tipo, monto, fecha ?? Fecha10Nov, descripcion);

    // ---------- ListarAsync ----------

    [Fact]
    public async Task ListarAsync_HayMovimientosDeOtroUsuario_SoloDevuelveLosDelUsuarioActual()
    {
        // Arrange
        var propio = AgregarMovimiento(Usuario, _comida, 5000m);
        AgregarMovimiento(OtroUsuario, _comida, 9000m);

        // Act
        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, null, null);

        // Assert
        var movimiento = Assert.Single(resultado);
        Assert.Equal(propio.Id, movimiento.Id);
    }

    [Fact]
    public async Task ListarAsync_SinMovimientos_DevuelveListaVacia()
    {
        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, null, null);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ListarAsync_ConMovimiento_IncluyeElNombreDeLaCategoria()
    {
        AgregarMovimiento(Usuario, _salario, 450000m);

        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, null, null);

        var movimiento = Assert.Single(resultado);
        Assert.Equal("Salario", movimiento.Categoria);
        Assert.Equal(TipoMovimiento.Ingreso, movimiento.Tipo);
        Assert.Equal(450000m, movimiento.Monto);
    }

    [Fact]
    public async Task ListarAsync_CategoriaYaNoExisteEnCatalogo_DevuelveSinCategoria()
    {
        var huerfana = new Categoria { Id = Guid.NewGuid(), Nombre = "Borrada", Tipo = TipoMovimiento.Gasto };
        AgregarMovimiento(Usuario, huerfana, 1000m);

        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, null, null);

        Assert.Equal("Sin categoría", Assert.Single(resultado).Categoria);
    }

    [Fact]
    public async Task ListarAsync_RangoDeFechas_IncluyeLosLimitesYExcluyeLoDemas()
    {
        AgregarMovimiento(Usuario, _comida, 100m, new DateOnly(2026, 10, 31));
        var primero = AgregarMovimiento(Usuario, _comida, 200m, new DateOnly(2026, 11, 1));
        var ultimo = AgregarMovimiento(Usuario, _comida, 300m, new DateOnly(2026, 11, 30));
        AgregarMovimiento(Usuario, _comida, 400m, new DateOnly(2026, 12, 1));

        var resultado = await CrearFlujo().ListarAsync(
            Usuario, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), null, null);

        Assert.Equal([ultimo.Id, primero.Id], resultado.Select(m => m.Id));
    }

    [Fact]
    public async Task ListarAsync_DesdeIgualAHasta_DevuelveLosDeEseDia()
    {
        var delDia = AgregarMovimiento(Usuario, _comida, 100m, Fecha10Nov);
        AgregarMovimiento(Usuario, _comida, 200m, new DateOnly(2026, 11, 11));

        var resultado = await CrearFlujo().ListarAsync(Usuario, Fecha10Nov, Fecha10Nov, null, null);

        Assert.Equal(delDia.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarAsync_DesdeMayorQueHasta_LanzaReglaNegocio()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().ListarAsync(Usuario, new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 1), null, null));
    }

    [Fact]
    public async Task ListarAsync_FiltroPorCategoria_SoloDevuelveEsaCategoria()
    {
        var comida = AgregarMovimiento(Usuario, _comida, 100m);
        AgregarMovimiento(Usuario, _transporte, 200m);

        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, _comida.Id, null);

        Assert.Equal(comida.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarAsync_FiltroPorTipo_SoloDevuelveEseTipo()
    {
        AgregarMovimiento(Usuario, _comida, 100m);
        var ingreso = AgregarMovimiento(Usuario, _salario, 200m);

        var resultado = await CrearFlujo().ListarAsync(Usuario, null, null, null, TipoMovimiento.Ingreso);

        Assert.Equal(ingreso.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarAsync_TipoFueraDelEnum_LanzaReglaNegocio()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().ListarAsync(Usuario, null, null, null, (TipoMovimiento)99));
    }

    // ---------- CrearAsync ----------

    [Fact]
    public async Task CrearAsync_SolicitudValida_DevuelveDtoYGuardaElMovimiento()
    {
        // Arrange
        var solicitud = Solicitud(_comida, 12500.50m, Fecha10Nov, "  Almuerzo  ");

        // Act
        var dto = await CrearFlujo().CrearAsync(Usuario, solicitud);

        // Assert
        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal(_comida.Id, dto.CategoriaId);
        Assert.Equal("Alimentación", dto.Categoria);
        Assert.Equal(TipoMovimiento.Gasto, dto.Tipo);
        Assert.Equal(12500.50m, dto.Monto);
        Assert.Equal(Fecha10Nov, dto.Fecha);
        Assert.Equal("Almuerzo", dto.Descripcion);

        var guardado = Assert.Single(_transaccionDA.Transacciones);
        Assert.Equal(dto.Id, guardado.Id);
        Assert.Equal(Usuario, guardado.UsuarioId);
    }

    [Fact]
    public async Task CrearAsync_SolicitudValida_RegistraLaFechaDelReloj()
    {
        await CrearFlujo().CrearAsync(Usuario, Solicitud(_comida, 100m));

        var guardado = Assert.Single(_transaccionDA.Transacciones);
        Assert.Equal(_reloj.GetUtcNow().UtcDateTime, guardado.FechaRegistroUtc);
        Assert.Equal(DateTimeKind.Utc, guardado.FechaRegistroUtc.Kind);
    }

    [Fact]
    public async Task CrearAsync_DescripcionEnBlanco_GuardaDescripcionNula()
    {
        var dto = await CrearFlujo().CrearAsync(Usuario, Solicitud(_comida, 100m, descripcion: "   "));

        Assert.Null(dto.Descripcion);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-0.01")]
    [InlineData("10.001")]
    [InlineData("0.005")]
    public async Task CrearAsync_MontoInvalido_LanzaReglaNegocioYNoGuarda(string montoTexto)
    {
        var monto = decimal.Parse(montoTexto, System.Globalization.CultureInfo.InvariantCulture);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().CrearAsync(Usuario, Solicitud(_comida, monto)));

        Assert.Empty(_transaccionDA.Transacciones);
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("10.5")]
    [InlineData("10.50")]
    [InlineData("9999999999999999.99")]
    public async Task CrearAsync_MontoEnElLimiteValido_SeGuardaSinRedondear(string montoTexto)
    {
        var monto = decimal.Parse(montoTexto, System.Globalization.CultureInfo.InvariantCulture);

        var dto = await CrearFlujo().CrearAsync(Usuario, Solicitud(_comida, monto));

        Assert.Equal(monto, dto.Monto);
    }

    [Fact]
    public async Task CrearAsync_CategoriaInexistente_LanzaRecursoNoEncontrado()
    {
        var solicitud = new MovimientoSolicitudDto(Guid.NewGuid(), TipoMovimiento.Gasto, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().CrearAsync(Usuario, solicitud));

        Assert.Empty(_transaccionDA.Transacciones);
    }

    [Fact]
    public async Task CrearAsync_CategoriaDeTipoDistinto_LanzaReglaNegocio()
    {
        // Categoría de ingreso usada en un gasto.
        var solicitud = new MovimientoSolicitudDto(_salario.Id, TipoMovimiento.Gasto, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().CrearAsync(Usuario, solicitud));

        Assert.Empty(_transaccionDA.Transacciones);
    }

    [Fact]
    public async Task CrearAsync_TipoFueraDelEnum_LanzaReglaNegocio()
    {
        var solicitud = new MovimientoSolicitudDto(_comida.Id, (TipoMovimiento)99, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinCategoria_LanzaReglaNegocio()
    {
        var solicitud = new MovimientoSolicitudDto(null, TipoMovimiento.Gasto, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinTipo_LanzaReglaNegocio()
    {
        var solicitud = new MovimientoSolicitudDto(_comida.Id, null, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinMonto_LanzaReglaNegocio()
    {
        var solicitud = new MovimientoSolicitudDto(_comida.Id, TipoMovimiento.Gasto, null, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinFecha_LanzaReglaNegocio()
    {
        var solicitud = new MovimientoSolicitudDto(_comida.Id, TipoMovimiento.Gasto, 100m, null, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_DescripcionDeMasDe250Caracteres_LanzaReglaNegocio()
    {
        var solicitud = Solicitud(_comida, 100m, descripcion: new string('a', 251));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    // ---------- EditarAsync ----------

    [Fact]
    public async Task EditarAsync_SolicitudValida_ActualizaYGuardaCambios()
    {
        // Arrange
        var existente = AgregarMovimiento(Usuario, _comida, 100m);
        var solicitud = Solicitud(_transporte, 2500.75m, new DateOnly(2026, 11, 20), "Bus");

        // Act
        var dto = await CrearFlujo().EditarAsync(Usuario, existente.Id, solicitud);

        // Assert
        Assert.Equal(existente.Id, dto.Id);
        Assert.Equal("Transporte", dto.Categoria);
        Assert.Equal(2500.75m, dto.Monto);
        Assert.Equal(new DateOnly(2026, 11, 20), dto.Fecha);
        Assert.Equal("Bus", dto.Descripcion);
        Assert.Equal(2500.75m, existente.Monto);
        Assert.Equal(1, _transaccionDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_IdInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EditarAsync(Usuario, Guid.NewGuid(), Solicitud(_comida, 100m)));

        Assert.Equal(0, _transaccionDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_MovimientoDeOtroUsuario_LanzaRecursoNoEncontradoYNoLoModifica()
    {
        var ajeno = AgregarMovimiento(OtroUsuario, _comida, 100m);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EditarAsync(Usuario, ajeno.Id, Solicitud(_comida, 999m)));

        Assert.Equal(100m, ajeno.Monto);
        Assert.Equal(0, _transaccionDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_MontoConTresDecimales_LanzaReglaNegocioYNoModifica()
    {
        var existente = AgregarMovimiento(Usuario, _comida, 100m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().EditarAsync(Usuario, existente.Id, Solicitud(_comida, 10.555m)));

        Assert.Equal(100m, existente.Monto);
        Assert.Equal(0, _transaccionDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_CategoriaDeTipoDistinto_LanzaReglaNegocio()
    {
        var existente = AgregarMovimiento(Usuario, _comida, 100m);
        var solicitud = new MovimientoSolicitudDto(_salario.Id, TipoMovimiento.Gasto, 100m, Fecha10Nov, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().EditarAsync(Usuario, existente.Id, solicitud));

        Assert.Equal(_comida.Id, existente.CategoriaId);
    }

    // ---------- EliminarAsync ----------

    [Fact]
    public async Task EliminarAsync_MovimientoPropio_LoElimina()
    {
        var existente = AgregarMovimiento(Usuario, _comida, 100m);
        var otro = AgregarMovimiento(Usuario, _transporte, 200m);

        await CrearFlujo().EliminarAsync(Usuario, existente.Id);

        Assert.Equal(otro.Id, Assert.Single(_transaccionDA.Transacciones).Id);
    }

    [Fact]
    public async Task EliminarAsync_IdInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EliminarAsync(Usuario, Guid.NewGuid()));
    }

    [Fact]
    public async Task EliminarAsync_MovimientoDeOtroUsuario_LanzaRecursoNoEncontradoYNoLoElimina()
    {
        var ajeno = AgregarMovimiento(OtroUsuario, _comida, 100m);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EliminarAsync(Usuario, ajeno.Id));

        Assert.Contains(ajeno, _transaccionDA.Transacciones);
    }
}
