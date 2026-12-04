using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Flujo;
using Norte.Pruebas.Unitarias.Fakes;
using Norte.Reglas;

namespace Norte.Pruebas.Unitarias.Flujo;

public class DeudaFlujoPruebas
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Luis = Guid.NewGuid();

    // "Hoy" en todas las pruebas: 3 de diciembre de 2026.
    private static readonly DateOnly Hoy = new(2026, 12, 3);

    private static DeudaFlujo NuevoFlujo(DeudaDAFake da) =>
        new(da, CategoriasPrueba.Catalogo(), new ReglaMontoPositivo(), new RelojFijo(2026, 12, 3));

    private static Deuda NuevaDeuda(Guid usuarioId, string nombre, decimal total, DateOnly vence) =>
        Deuda.Crear(usuarioId, nombre, TipoDeuda.Prestamo, total, vence, esRecurrente: false, categoriaId: CategoriasPrueba.Servicios.Id);

    private static DeudaSolicitudDto Solicitud(decimal? monto = 300000m) =>
        new("Tarjeta Visa", TipoDeuda.TarjetaCredito, monto, new DateOnly(2026, 12, 28), true, CategoriasPrueba.Servicios.Id);

    // ---------- Crear ----------

    [Fact]
    public async Task CrearAsync_DatosValidos_GuardaYDevuelveElEstado()
    {
        var da = new DeudaDAFake();

        var respuesta = await NuevoFlujo(da).CrearAsync(Ana, Solicitud());

        var guardada = Assert.Single(da.Deudas);
        Assert.Equal(Ana, guardada.UsuarioId);
        Assert.Equal(guardada.Id, respuesta.Id);
        Assert.Equal(300000m, respuesta.MontoPendiente);
        Assert.Equal(0m, respuesta.PorcentajePagado);
        Assert.Equal(EstadoPago.AlDia, respuesta.Estado); // vence en 25 días
        Assert.True(respuesta.EsRecurrente);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(1.005)]
    public async Task CrearAsync_MontoInvalido_LanzaReglaNegocioYNoGuarda(decimal monto)
    {
        var da = new DeudaDAFake();

        await Assert.ThrowsAsync<ReglaNegocioException>(() => NuevoFlujo(da).CrearAsync(Ana, Solicitud(monto)));
        Assert.Empty(da.Deudas);
    }

    [Fact]
    public async Task CrearAsync_SinMonto_LanzaReglaNegocio()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(new DeudaDAFake()).CrearAsync(Ana, Solicitud(monto: null)));
    }

    [Fact]
    public async Task CrearAsync_RecurrenteYaVencida_LanzaReglaNegocioYNoGuarda()
    {
        var da = new DeudaDAFake();
        var solicitud = new DeudaSolicitudDto("Streaming", TipoDeuda.Suscripcion, 8000m, Hoy.AddDays(-1), true, CategoriasPrueba.Servicios.Id);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => NuevoFlujo(da).CrearAsync(Ana, solicitud));
        Assert.Empty(da.Deudas);
    }

    [Fact]
    public async Task CrearAsync_RecurrenteQueVenceHoy_SeGuarda()
    {
        var da = new DeudaDAFake();
        var solicitud = new DeudaSolicitudDto("Streaming", TipoDeuda.Suscripcion, 8000m, Hoy, true, CategoriasPrueba.Servicios.Id);

        var respuesta = await NuevoFlujo(da).CrearAsync(Ana, solicitud);

        Assert.Single(da.Deudas);
        Assert.Equal(EstadoPago.Pendiente, respuesta.Estado);
    }

    [Fact]
    public async Task CrearAsync_NoRecurrenteYaVencida_SeGuardaComoAtrasada()
    {
        var da = new DeudaDAFake();
        var solicitud = new DeudaSolicitudDto("Préstamo", TipoDeuda.Prestamo, 50000m, Hoy.AddDays(-30), false, CategoriasPrueba.Servicios.Id);

        var respuesta = await NuevoFlujo(da).CrearAsync(Ana, solicitud);

        Assert.Equal(EstadoPago.Atrasado, respuesta.Estado);
    }

    // ---------- Listar ----------

    [Fact]
    public async Task ListarAsync_SoloDelUsuarioOrdenadasYConEstadoDeHoy()
    {
        var da = new DeudaDAFake(
            NuevaDeuda(Ana, "Gimnasio", 18500m, Hoy.AddDays(20)),
            NuevaDeuda(Luis, "De Luis", 1000m, Hoy),
            NuevaDeuda(Ana, "Préstamo", 162500m, Hoy.AddDays(-2)),
            NuevaDeuda(Ana, "Alquiler", 220000m, Hoy.AddDays(5)));

        var lista = await NuevoFlujo(da).ListarAsync(Ana, activas: true);

        Assert.Equal(new[] { "Préstamo", "Alquiler", "Gimnasio" }, lista.Select(d => d.Nombre));
        Assert.Equal(
            new[] { EstadoPago.Atrasado, EstadoPago.Pendiente, EstadoPago.AlDia },
            lista.Select(d => d.Estado));
    }

    [Fact]
    public async Task ListarAsync_SinDeudas_DevuelveListaVacia()
    {
        Assert.Empty(await NuevoFlujo(new DeudaDAFake()).ListarAsync(Ana, activas: true));
    }

    // ---------- Registrar pago ----------

    [Fact]
    public async Task RegistrarPagoAsync_Parcial_GuardaElPagoYDevuelveElSaldoNuevo()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 162500m, Hoy.AddDays(-2));
        var da = new DeudaDAFake(deuda);

        var respuesta = await NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(97500m, null));

        Assert.Equal(65000m, respuesta.MontoPendiente);
        Assert.Equal(60m, respuesta.PorcentajePagado);
        Assert.Equal(EstadoPago.Atrasado, respuesta.Estado); // vencida y todavía con saldo
        var pago = Assert.Single(da.PagosGuardados);
        Assert.Equal(Hoy, pago.Fecha); // sin fecha se usa la de hoy
        Assert.Equal(deuda.Id, pago.DeudaId);
    }

    [Fact]
    public async Task RegistrarPagoAsync_SaldoCompleto_QuedaAlDia()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(-2));
        var da = new DeudaDAFake(deuda);

        var respuesta = await NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(1000m, Hoy));

        Assert.Equal(0m, respuesta.MontoPendiente);
        Assert.Equal(100m, respuesta.PorcentajePagado);
        Assert.Equal(EstadoPago.AlDia, respuesta.Estado);
    }

    [Fact]
    public async Task RegistrarPagoAsync_FechaPasada_SeRespeta()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy);
        var da = new DeudaDAFake(deuda);
        var ayer = Hoy.AddDays(-1);

        await NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(10m, ayer));

        Assert.Equal(ayer, Assert.Single(da.PagosGuardados).Fecha);
    }

    [Fact]
    public async Task RegistrarPagoAsync_FechaFutura_LanzaReglaNegocioYNoGuarda()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy);
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(10m, Hoy.AddDays(1))));
        Assert.Empty(da.PagosGuardados);
        Assert.Equal(1000m, deuda.MontoPendiente);
    }

    [Fact]
    public async Task RegistrarPagoAsync_DeudaDeOtroUsuario_LanzaNoEncontrado()
    {
        var deudaDeLuis = NuevaDeuda(Luis, "De Luis", 1000m, Hoy);
        var da = new DeudaDAFake(deudaDeLuis);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevoFlujo(da).RegistrarPagoAsync(Ana, deudaDeLuis.Id, new PagoSolicitudDto(10m, null)));
        Assert.Equal(1000m, deudaDeLuis.MontoPendiente);
    }

    [Fact]
    public async Task RegistrarPagoAsync_DeudaInexistente_LanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevoFlujo(new DeudaDAFake()).RegistrarPagoAsync(Ana, Guid.NewGuid(), new PagoSolicitudDto(10m, null)));
    }

    [Fact]
    public async Task RegistrarPagoAsync_MayorQueElSaldo_LanzaReglaNegocioYNoGuarda()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy);
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(1000.01m, null)));
        Assert.Empty(da.PagosGuardados);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(5.555)]
    public async Task RegistrarPagoAsync_MontoInvalido_LanzaReglaNegocio(decimal monto)
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(new DeudaDAFake(deuda)).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(monto, null)));
    }

    [Fact]
    public async Task RegistrarPagoAsync_HoyEsEnUtc_NoSegunLaHoraLocal()
    {
        // 2 de dic. a las 21:00 en Costa Rica (-06:00) ya es 3 de dic. en UTC: un pago con
        // fecha 3 de dic. no es "futuro".
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 2, 21, 0, 0, TimeSpan.FromHours(-6)));
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy);
        var da = new DeudaDAFake(deuda);
        var flujo = new DeudaFlujo(da, CategoriasPrueba.Catalogo(), new ReglaMontoPositivo(), reloj);

        await flujo.RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(10m, Hoy));

        Assert.Single(da.PagosGuardados);
    }

    // ---------- Categoría ----------

    [Fact]
    public async Task CrearAsync_CategoriaInexistente_LanzaReglaNegocio()
    {
        var solicitud = Solicitud() with { CategoriaId = Guid.NewGuid() };

        await Assert.ThrowsAsync<ReglaNegocioException>(() => NuevoFlujo(new DeudaDAFake()).CrearAsync(Ana, solicitud));
    }

    [Fact]
    public async Task CrearAsync_CategoriaDeIngreso_LanzaReglaNegocio()
    {
        var da = new DeudaDAFake();
        var solicitud = Solicitud() with { CategoriaId = CategoriasPrueba.Salario.Id };

        await Assert.ThrowsAsync<ReglaNegocioException>(() => NuevoFlujo(da).CrearAsync(Ana, solicitud));
        Assert.Empty(da.Deudas);
    }

    [Fact]
    public async Task CrearAsync_SinCategoria_LanzaReglaNegocio()
    {
        var solicitud = Solicitud() with { CategoriaId = null };

        await Assert.ThrowsAsync<ReglaNegocioException>(() => NuevoFlujo(new DeudaDAFake()).CrearAsync(Ana, solicitud));
    }

    [Fact]
    public async Task CrearAsync_CategoriaDeGasto_DevuelveSuNombre()
    {
        var respuesta = await NuevoFlujo(new DeudaDAFake()).CrearAsync(Ana, Solicitud());

        Assert.Equal(CategoriasPrueba.Servicios.Id, respuesta.CategoriaId);
        Assert.Equal("Servicios", respuesta.CategoriaNombre);
    }

    [Fact]
    public async Task ListarAsync_IncluyeElNombreDeLaCategoria()
    {
        var da = new DeudaDAFake(NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20)));

        var lista = await NuevoFlujo(da).ListarAsync(Ana, activas: true);

        Assert.Equal("Servicios", Assert.Single(lista).CategoriaNombre);
    }

    // ---------- Editar ----------

    private static DeudaEdicionDto Edicion(Deuda deuda, decimal total = 1200m, uint? version = null) =>
        new("Préstamo del carro", TipoDeuda.Prestamo, CategoriasPrueba.Servicios.Id, total,
            Hoy.AddDays(30), false, version ?? deuda.Version);

    [Fact]
    public async Task EditarAsync_DatosValidos_GuardaYDevuelveElSaldoNuevo()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        deuda.RegistrarPago(400m, Hoy);
        var da = new DeudaDAFake(deuda);

        var respuesta = await NuevoFlujo(da).EditarAsync(Ana, deuda.Id, Edicion(deuda));

        Assert.Single(da.CambiosGuardados);
        Assert.Equal("Préstamo del carro", respuesta.Nombre);
        Assert.Equal(1200m, respuesta.MontoTotal);
        Assert.Equal(800m, respuesta.MontoPendiente);
    }

    [Fact]
    public async Task EditarAsync_VersionDistinta_LanzaConflictoYNoGuarda()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ConflictoException>(() =>
            NuevoFlujo(da).EditarAsync(Ana, deuda.Id, Edicion(deuda, version: deuda.Version + 1)));
        Assert.Empty(da.CambiosGuardados);
        Assert.Equal("Préstamo", deuda.Nombre);
    }

    [Fact]
    public async Task EditarAsync_DeudaDeOtroUsuario_LanzaNoEncontrado()
    {
        var deudaDeLuis = NuevaDeuda(Luis, "Préstamo", 1000m, Hoy.AddDays(20));
        var da = new DeudaDAFake(deudaDeLuis);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevoFlujo(da).EditarAsync(Ana, deudaDeLuis.Id, Edicion(deudaDeLuis)));
        Assert.Empty(da.CambiosGuardados);
    }

    [Fact]
    public async Task EditarAsync_TotalMenorQueLoPagado_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        deuda.RegistrarPago(400m, Hoy);
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(da).EditarAsync(Ana, deuda.Id, Edicion(deuda, total: 300m)));
        Assert.Empty(da.CambiosGuardados);
    }

    [Fact]
    public async Task EditarAsync_CategoriaDeIngreso_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        var solicitud = Edicion(deuda) with { CategoriaId = CategoriasPrueba.Salario.Id };

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(new DeudaDAFake(deuda)).EditarAsync(Ana, deuda.Id, solicitud));
    }

    // ---------- Desactivar y reactivar ----------

    [Fact]
    public async Task DesactivarAsync_ConLaVersionVista_LaGuardaInactiva()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        var da = new DeudaDAFake(deuda);

        var respuesta = await NuevoFlujo(da).DesactivarAsync(Ana, deuda.Id, new VersionSolicitudDto(deuda.Version));

        Assert.False(respuesta.EsActiva);
        Assert.Single(da.CambiosGuardados);
    }

    [Fact]
    public async Task DesactivarAsync_VersionDistinta_LanzaConflictoYSigueActiva()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ConflictoException>(() =>
            NuevoFlujo(da).DesactivarAsync(Ana, deuda.Id, new VersionSolicitudDto(deuda.Version + 1)));
        Assert.True(deuda.EsActiva);
        Assert.Empty(da.CambiosGuardados);
    }

    [Fact]
    public async Task DesactivarAsync_DeudaDeOtroUsuario_LanzaNoEncontrado()
    {
        var deudaDeLuis = NuevaDeuda(Luis, "Préstamo", 1000m, Hoy.AddDays(20));

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevoFlujo(new DeudaDAFake(deudaDeLuis)).DesactivarAsync(Ana, deudaDeLuis.Id, new VersionSolicitudDto(0)));
        Assert.True(deudaDeLuis.EsActiva);
    }

    [Fact]
    public async Task RegistrarPagoAsync_DeudaInactiva_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        deuda.Desactivar();
        var da = new DeudaDAFake(deuda);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            NuevoFlujo(da).RegistrarPagoAsync(Ana, deuda.Id, new PagoSolicitudDto(100m, null)));
        Assert.Empty(da.PagosGuardados);
    }

    [Fact]
    public async Task ListarAsync_SeparaActivasEInactivas()
    {
        var activa = NuevaDeuda(Ana, "Tarjeta", 1000m, Hoy.AddDays(20));
        var inactiva = NuevaDeuda(Ana, "Gimnasio", 500m, Hoy.AddDays(20));
        inactiva.Desactivar();
        var flujo = NuevoFlujo(new DeudaDAFake(activa, inactiva));

        Assert.Equal("Tarjeta", Assert.Single(await flujo.ListarAsync(Ana, activas: true)).Nombre);
        var lista = await flujo.ListarAsync(Ana, activas: false);
        Assert.Equal("Gimnasio", Assert.Single(lista).Nombre);
        Assert.False(lista[0].EsActiva);
    }

    [Fact]
    public async Task ReactivarAsync_RecurrenteEnPausaVariosMeses_NoGeneraPagos()
    {
        // Recurrente creada en agosto (con "hoy" de agosto) y desactivada antes de vencer.
        var deuda = Deuda.Crear(Ana, "Streaming", TipoDeuda.Suscripcion, 8000m, new DateOnly(2026, 8, 10),
            esRecurrente: true, categoriaId: CategoriasPrueba.Servicios.Id);
        deuda.Desactivar();
        var da = new DeudaDAFake(deuda);

        var respuesta = await NuevoFlujo(da).ReactivarAsync(Ana, deuda.Id, new VersionSolicitudDto(deuda.Version));

        Assert.True(respuesta.EsActiva);
        Assert.Equal(new DateOnly(2026, 12, 10), respuesta.FechaVencimiento);
        Assert.Equal(8000m, respuesta.MontoPendiente);
        Assert.Empty(deuda.Pagos);
        Assert.Empty(da.PagosGuardados);
    }

    // ---------- Historial de pagos ----------

    [Fact]
    public async Task ListarPagosAsync_DelMasRecienteAlMasAntiguo()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        deuda.RegistrarPago(100m, Hoy.AddDays(-10));
        deuda.RegistrarPago(200m, Hoy);
        deuda.RegistrarPago(300m, Hoy.AddDays(-5));

        var pagos = await NuevoFlujo(new DeudaDAFake(deuda)).ListarPagosAsync(Ana, deuda.Id);

        Assert.Equal([200m, 300m, 100m], pagos.Select(p => p.Monto));
        Assert.Equal([Hoy, Hoy.AddDays(-5), Hoy.AddDays(-10)], pagos.Select(p => p.Fecha));
    }

    [Fact]
    public async Task ListarPagosAsync_SinPagos_DevuelveListaVacia()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));

        Assert.Empty(await NuevoFlujo(new DeudaDAFake(deuda)).ListarPagosAsync(Ana, deuda.Id));
    }

    [Fact]
    public async Task ListarPagosAsync_DeudaDeOtroUsuario_LanzaNoEncontrado()
    {
        var deudaDeLuis = NuevaDeuda(Luis, "Préstamo", 1000m, Hoy.AddDays(20));
        deudaDeLuis.RegistrarPago(100m, Hoy);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevoFlujo(new DeudaDAFake(deudaDeLuis)).ListarPagosAsync(Ana, deudaDeLuis.Id));
    }

    [Fact]
    public async Task ListarPagosAsync_DistingueLosPagosAutomaticos()
    {
        // Recurrente que venció hace un mes: la renovación deja un pago automático; luego uno manual.
        var deuda = Deuda.Crear(Ana, "Streaming", TipoDeuda.Suscripcion, 8000m, Hoy.AddMonths(-1),
            esRecurrente: true, categoriaId: CategoriasPrueba.Servicios.Id);
        deuda.RenovarHasta(Hoy.AddDays(-1));
        deuda.RegistrarPago(500m, Hoy);

        var pagos = await NuevoFlujo(new DeudaDAFake(deuda)).ListarPagosAsync(Ana, deuda.Id);

        Assert.Equal(2, pagos.Count);
        Assert.False(pagos[0].EsAutomatico); // el manual de hoy
        Assert.True(pagos[1].EsAutomatico);  // el cargo automático del mes pasado
        Assert.Equal(8000m, pagos[1].Monto);
    }

    [Fact]
    public async Task ListarPagosAsync_DeudaInactiva_TambienMuestraSuHistorial()
    {
        var deuda = NuevaDeuda(Ana, "Préstamo", 1000m, Hoy.AddDays(20));
        deuda.RegistrarPago(100m, Hoy);
        deuda.Desactivar();

        Assert.Single(await NuevoFlujo(new DeudaDAFake(deuda)).ListarPagosAsync(Ana, deuda.Id));
    }
}
