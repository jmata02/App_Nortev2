using System.Globalization;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Metas;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

/// <summary>
/// Flujo de metas de ahorro con DA falso en memoria y la regla de monto real (es pura).
/// </summary>
public class MetaAhorroFlujoPruebas
{
    private static readonly Guid Usuario = Guid.NewGuid();
    private static readonly Guid OtroUsuario = Guid.NewGuid();
    private static readonly DateOnly FechaLimite = new(2027, 6, 30);
    private static readonly DateOnly Hoy = new(2026, 11, 26);

    private readonly MetaAhorroDAFake _metaDA = new();

    private MetaAhorroFlujo CrearFlujo() => new(_metaDA, new ReglaMontoPositivo());

    private MetaAhorro AgregarMeta(Guid usuarioId, decimal montoObjetivo, string nombre = "Viaje", DateOnly? fechaLimite = null)
    {
        var meta = MetaAhorro.Crear(usuarioId, nombre, montoObjetivo, fechaLimite ?? FechaLimite);
        _metaDA.Metas.Add(meta);
        return meta;
    }

    private static decimal Dinero(string texto) => decimal.Parse(texto, CultureInfo.InvariantCulture);

    // ---------- ListarAsync ----------

    [Fact]
    public async Task ListarAsync_HayMetasDeOtroUsuario_SoloDevuelveLasDelUsuarioActual()
    {
        // Arrange
        var propia = AgregarMeta(Usuario, 1000m);
        AgregarMeta(OtroUsuario, 5000m);

        // Act
        var resultado = await CrearFlujo().ListarAsync(Usuario);

        // Assert
        Assert.Equal(propia.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarAsync_SinMetas_DevuelveListaVacia()
    {
        var resultado = await CrearFlujo().ListarAsync(Usuario);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ListarAsync_MetaConAportes_CalculaAhorradoYAvance()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        meta.RegistrarAporte(250m, new DateOnly(2026, 10, 1));
        meta.RegistrarAporte(125.50m, new DateOnly(2026, 11, 1));

        var dto = Assert.Single(await CrearFlujo().ListarAsync(Usuario));

        Assert.Equal(375.50m, dto.MontoAhorrado);
        Assert.Equal(37.55m, dto.PorcentajeAvance);
        Assert.False(dto.EstaCompletada);
    }

    [Fact]
    public async Task ListarAsync_MetaConAportes_DevuelveAportesDelMasRecienteAlMasAntiguo()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        var viejo = meta.RegistrarAporte(10m, new DateOnly(2026, 9, 1));
        var nuevo = meta.RegistrarAporte(20m, new DateOnly(2026, 11, 1));
        var medio = meta.RegistrarAporte(30m, new DateOnly(2026, 10, 1));

        var dto = Assert.Single(await CrearFlujo().ListarAsync(Usuario));

        Assert.Equal([nuevo.Id, medio.Id, viejo.Id], dto.Aportes.Select(a => a.Id));
    }

    // ---------- CrearAsync ----------

    [Fact]
    public async Task CrearAsync_SolicitudValida_DevuelveDtoSinAportesYGuardaLaMeta()
    {
        // Arrange
        var solicitud = new MetaSolicitudDto("  Fondo de emergencia  ", 300000.75m, FechaLimite);

        // Act
        var dto = await CrearFlujo().CrearAsync(Usuario, solicitud);

        // Assert
        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal("Fondo de emergencia", dto.Nombre);
        Assert.Equal(300000.75m, dto.MontoObjetivo);
        Assert.Equal(FechaLimite, dto.FechaLimite);
        Assert.Equal(0m, dto.MontoAhorrado);
        Assert.Equal(0m, dto.PorcentajeAvance);
        Assert.False(dto.EstaCompletada);
        Assert.Empty(dto.Aportes);

        var guardada = Assert.Single(_metaDA.Metas);
        Assert.Equal(dto.Id, guardada.Id);
        Assert.Equal(Usuario, guardada.UsuarioId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-100")]
    [InlineData("-0.01")]
    [InlineData("100.001")]
    [InlineData("0.009")]
    public async Task CrearAsync_MontoObjetivoInvalido_LanzaReglaNegocioYNoGuarda(string montoTexto)
    {
        var solicitud = new MetaSolicitudDto("Viaje", Dinero(montoTexto), FechaLimite);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));

        Assert.Empty(_metaDA.Metas);
    }

    [Fact]
    public async Task CrearAsync_MontoObjetivoMinimo_SeGuarda()
    {
        var dto = await CrearFlujo().CrearAsync(Usuario, new MetaSolicitudDto("Viaje", 0.01m, FechaLimite));

        Assert.Equal(0.01m, dto.MontoObjetivo);
    }

    [Fact]
    public async Task CrearAsync_MontoObjetivoMayorQueLaColumna_LanzaReglaNegocio()
    {
        // La regla solo mira signo y decimales; el tope de numeric(18,2) lo protege la entidad.
        var solicitud = new MetaSolicitudDto("Viaje", 10000000000000000m, FechaLimite);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CrearAsync_NombreVacio_LanzaReglaNegocio(string? nombre)
    {
        var solicitud = new MetaSolicitudDto(nombre, 1000m, FechaLimite);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_NombreDeMasDe100Caracteres_LanzaReglaNegocio()
    {
        var solicitud = new MetaSolicitudDto(new string('x', 101), 1000m, FechaLimite);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinMontoObjetivo_LanzaReglaNegocio()
    {
        var solicitud = new MetaSolicitudDto("Viaje", null, FechaLimite);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    [Fact]
    public async Task CrearAsync_SinFechaLimite_LanzaReglaNegocio()
    {
        var solicitud = new MetaSolicitudDto("Viaje", 1000m, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearFlujo().CrearAsync(Usuario, solicitud));
    }

    // ---------- EditarAsync ----------

    [Fact]
    public async Task EditarAsync_SolicitudValida_ActualizaYGuardaCambios()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        meta.RegistrarAporte(500m, Hoy);
        var nuevaFecha = new DateOnly(2027, 12, 31);

        var dto = await CrearFlujo().EditarAsync(Usuario, meta.Id, new MetaSolicitudDto("Carro", 2000m, nuevaFecha));

        Assert.Equal("Carro", dto.Nombre);
        Assert.Equal(2000m, dto.MontoObjetivo);
        Assert.Equal(nuevaFecha, dto.FechaLimite);
        Assert.Equal(25m, dto.PorcentajeAvance);
        Assert.Equal(1, _metaDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_BajarObjetivoPorDebajoDeLoAhorrado_QuedaCompletada()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        meta.RegistrarAporte(600m, Hoy);

        var dto = await CrearFlujo().EditarAsync(Usuario, meta.Id, new MetaSolicitudDto("Viaje", 500m, FechaLimite));

        Assert.True(dto.EstaCompletada);
        Assert.Equal(120m, dto.PorcentajeAvance);
    }

    [Fact]
    public async Task EditarAsync_IdInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EditarAsync(Usuario, Guid.NewGuid(), new MetaSolicitudDto("Viaje", 1000m, FechaLimite)));
    }

    [Fact]
    public async Task EditarAsync_MetaDeOtroUsuario_LanzaRecursoNoEncontradoYNoLaModifica()
    {
        var ajena = AgregarMeta(OtroUsuario, 1000m, "Ajena");

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EditarAsync(Usuario, ajena.Id, new MetaSolicitudDto("Robada", 1m, FechaLimite)));

        Assert.Equal("Ajena", ajena.Nombre);
        Assert.Equal(0, _metaDA.GuardarCambiosLlamadas);
    }

    [Fact]
    public async Task EditarAsync_MontoObjetivoConTresDecimales_LanzaReglaNegocioYNoModifica()
    {
        var meta = AgregarMeta(Usuario, 1000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().EditarAsync(Usuario, meta.Id, new MetaSolicitudDto("Viaje", 1000.001m, FechaLimite)));

        Assert.Equal(1000m, meta.MontoObjetivo);
        Assert.Equal(0, _metaDA.GuardarCambiosLlamadas);
    }

    // ---------- RegistrarAporteAsync ----------

    [Fact]
    public async Task RegistrarAporteAsync_AporteValido_SumaAlMontoAhorradoYLoPersiste()
    {
        // Arrange
        var meta = AgregarMeta(Usuario, 1000m);

        // Act
        var dto = await CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(250.25m, Hoy));

        // Assert
        Assert.Equal(250.25m, dto.MontoAhorrado);
        var aporte = Assert.Single(dto.Aportes);
        Assert.Equal(250.25m, aporte.Monto);
        Assert.Equal(Hoy, aporte.Fecha);
        Assert.Equal(aporte.Id, Assert.Single(_metaDA.AportesRegistrados).Id);
    }

    [Fact]
    public async Task RegistrarAporteAsync_VariosAportes_AcumulaElMontoAhorrado()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        var flujo = CrearFlujo();

        await flujo.RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(0.10m, Hoy));
        await flujo.RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(0.20m, Hoy));
        var dto = await flujo.RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(99.70m, Hoy));

        // Con decimal, 0.10 + 0.20 es exactamente 0.30 (con double no lo sería).
        Assert.Equal(100.00m, dto.MontoAhorrado);
        Assert.Equal(10m, dto.PorcentajeAvance);
        Assert.Equal(3, dto.Aportes.Count);
    }

    [Theory]
    [InlineData("3", "1", "33.33")]       // 33.333... se corta
    [InlineData("3", "2", "66.66")]       // 66.666... se corta (no sube a 66.67)
    [InlineData("200", "0.01", "0")]      // 0.005: se corta a 0.00
    [InlineData("8", "1", "12.5")]
    [InlineData("1000", "999.99", "99.99")] // 99.999 no llega a 100: falta un céntimo
    public async Task RegistrarAporteAsync_PorcentajeConDecimales_SeCortaADosDecimales(
        string objetivo, string aporte, string esperado)
    {
        var meta = AgregarMeta(Usuario, Dinero(objetivo));

        var dto = await CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(Dinero(aporte), Hoy));

        Assert.Equal(Dinero(esperado), dto.PorcentajeAvance);
    }

    [Fact]
    public async Task RegistrarAporteAsync_FaltaUnCentimo_NoEstaCompletada()
    {
        var meta = AgregarMeta(Usuario, 1000m);

        var dto = await CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(999.99m, Hoy));

        Assert.False(dto.EstaCompletada);
        Assert.True(dto.PorcentajeAvance < 100m); // nunca muestra 100 % sin estar completada
    }

    [Fact]
    public async Task RegistrarAporteAsync_AlcanzaExactamenteElObjetivo_QuedaCompletadaAl100()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        meta.RegistrarAporte(999.99m, Hoy);

        var dto = await CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(0.01m, Hoy));

        Assert.True(dto.EstaCompletada);
        Assert.Equal(100m, dto.PorcentajeAvance);
        Assert.Equal(1000m, dto.MontoAhorrado);
    }

    [Fact]
    public async Task RegistrarAporteAsync_SuperaElObjetivo_QuedaCompletadaYPorcentajeMayorA100()
    {
        var meta = AgregarMeta(Usuario, 1000m);

        var dto = await CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(1500m, Hoy));

        Assert.True(dto.EstaCompletada);
        Assert.Equal(150m, dto.PorcentajeAvance);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    [InlineData("10.555")]
    [InlineData("0.001")]
    public async Task RegistrarAporteAsync_MontoInvalido_LanzaReglaNegocioYNoSuma(string montoTexto)
    {
        var meta = AgregarMeta(Usuario, 1000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(Dinero(montoTexto), Hoy)));

        Assert.Equal(0m, meta.MontoAhorrado());
        Assert.Empty(_metaDA.AportesRegistrados);
    }

    [Fact]
    public async Task RegistrarAporteAsync_SinMonto_LanzaReglaNegocio()
    {
        var meta = AgregarMeta(Usuario, 1000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(null, Hoy)));
    }

    [Fact]
    public async Task RegistrarAporteAsync_SinFecha_LanzaReglaNegocio()
    {
        var meta = AgregarMeta(Usuario, 1000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearFlujo().RegistrarAporteAsync(Usuario, meta.Id, new AporteSolicitudDto(100m, null)));
    }

    [Fact]
    public async Task RegistrarAporteAsync_MetaInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().RegistrarAporteAsync(Usuario, Guid.NewGuid(), new AporteSolicitudDto(100m, Hoy)));
    }

    [Fact]
    public async Task RegistrarAporteAsync_MetaDeOtroUsuario_LanzaRecursoNoEncontradoYNoSuma()
    {
        var ajena = AgregarMeta(OtroUsuario, 1000m);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().RegistrarAporteAsync(Usuario, ajena.Id, new AporteSolicitudDto(100m, Hoy)));

        Assert.Equal(0m, ajena.MontoAhorrado());
        Assert.Empty(_metaDA.AportesRegistrados);
    }

    // ---------- EliminarAsync ----------

    [Fact]
    public async Task EliminarAsync_MetaPropia_LaElimina()
    {
        var meta = AgregarMeta(Usuario, 1000m);
        var otra = AgregarMeta(Usuario, 2000m);

        await CrearFlujo().EliminarAsync(Usuario, meta.Id);

        Assert.Equal(otra.Id, Assert.Single(_metaDA.Metas).Id);
    }

    [Fact]
    public async Task EliminarAsync_IdInexistente_LanzaRecursoNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EliminarAsync(Usuario, Guid.NewGuid()));
    }

    [Fact]
    public async Task EliminarAsync_MetaDeOtroUsuario_LanzaRecursoNoEncontradoYNoLaElimina()
    {
        var ajena = AgregarMeta(OtroUsuario, 1000m);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CrearFlujo().EliminarAsync(Usuario, ajena.Id));

        Assert.Contains(ajena, _metaDA.Metas);
    }
}
