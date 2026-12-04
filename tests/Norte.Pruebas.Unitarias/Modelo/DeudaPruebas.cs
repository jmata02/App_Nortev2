using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Pruebas.Unitarias.Fakes;

namespace Norte.Pruebas.Unitarias.Modelo;

public class DeudaPruebas
{
    private static readonly Guid UsuarioId = Guid.NewGuid();
    private static readonly DateOnly Vencimiento = new(2026, 12, 15);

    private static Deuda NuevaDeuda(decimal montoTotal = 100m) =>
        Deuda.Crear(UsuarioId, "Tarjeta", TipoDeuda.TarjetaCredito, montoTotal, Vencimiento, esRecurrente: false, categoriaId: CategoriasPrueba.Servicios.Id);

    // ---------- Crear ----------

    [Fact]
    public void Crear_DatosValidos_SaldoIgualAlTotalYSinPagos()
    {
        var deuda = Deuda.Crear(UsuarioId, "  Préstamo  ", TipoDeuda.Prestamo, 2500.50m, Vencimiento, true, categoriaId: CategoriasPrueba.Servicios.Id);

        Assert.NotEqual(Guid.Empty, deuda.Id);
        Assert.Equal("Préstamo", deuda.Nombre);
        Assert.Equal(2500.50m, deuda.MontoTotal);
        Assert.Equal(2500.50m, deuda.MontoPendiente);
        Assert.Empty(deuda.Pagos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.005)]
    public void Crear_MontoTotalInvalido_LanzaReglaNegocio(decimal monto)
    {
        Assert.Throws<ReglaNegocioException>(() => NuevaDeuda(monto));
    }

    [Fact]
    public void Crear_SinNombre_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(UsuarioId, " ", TipoDeuda.Otro, 10m, Vencimiento, false, categoriaId: CategoriasPrueba.Servicios.Id));
    }

    [Fact]
    public void Crear_SinUsuario_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(Guid.Empty, "Tarjeta", TipoDeuda.Otro, 10m, Vencimiento, false, categoriaId: CategoriasPrueba.Servicios.Id));
    }

    [Fact]
    public void Crear_TipoInexistente_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(UsuarioId, "Tarjeta", (TipoDeuda)99, 10m, Vencimiento, false, categoriaId: CategoriasPrueba.Servicios.Id));
    }

    // ---------- RegistrarPago ----------

    [Fact]
    public void RegistrarPago_Parcial_DescuentaSaldoYGuardaElPago()
    {
        var deuda = NuevaDeuda(100m);
        var fecha = new DateOnly(2026, 12, 3);

        var pago = deuda.RegistrarPago(30.25m, fecha);

        Assert.Equal(69.75m, deuda.MontoPendiente);
        Assert.Equal(100m, deuda.MontoTotal);
        Assert.Same(pago, Assert.Single(deuda.Pagos));
        Assert.Equal(deuda.Id, pago.DeudaId);
        Assert.Equal(30.25m, pago.Monto);
        Assert.Equal(fecha, pago.Fecha);
        Assert.False(pago.EsAutomatico);
    }

    [Fact]
    public void RegistrarPago_Centimos_SinErrorDeRedondeo()
    {
        var deuda = NuevaDeuda(0.30m);

        deuda.RegistrarPago(0.10m, Vencimiento);
        deuda.RegistrarPago(0.20m, Vencimiento);

        Assert.Equal(0m, deuda.MontoPendiente);
        Assert.Equal(2, deuda.Pagos.Count);
    }

    [Fact]
    public void RegistrarPago_SaldoExacto_DejaLaDeudaEnCero()
    {
        var deuda = NuevaDeuda(100m);

        deuda.RegistrarPago(100m, Vencimiento);

        Assert.Equal(0m, deuda.MontoPendiente);
    }

    [Fact]
    public void RegistrarPago_MayorQueElSaldo_LanzaReglaNegocioYNoCambiaNada()
    {
        var deuda = NuevaDeuda(100m);

        Assert.Throws<ReglaNegocioException>(() => deuda.RegistrarPago(100.01m, Vencimiento));
        Assert.Equal(100m, deuda.MontoPendiente);
        Assert.Empty(deuda.Pagos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.001)]
    public void RegistrarPago_MontoInvalido_LanzaReglaNegocio(decimal monto)
    {
        var deuda = NuevaDeuda();

        Assert.Throws<ReglaNegocioException>(() => deuda.RegistrarPago(monto, Vencimiento));
        Assert.Empty(deuda.Pagos);
    }

    [Fact]
    public void RegistrarPago_DeudaYaPagada_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda(50m);
        deuda.RegistrarPago(50m, Vencimiento);

        Assert.Throws<ReglaNegocioException>(() => deuda.RegistrarPago(1m, Vencimiento));
    }

    [Fact]
    public void RegistrarPago_Automatico_QuedaMarcado()
    {
        var pago = NuevaDeuda().RegistrarPago(10m, Vencimiento, esAutomatico: true);

        Assert.True(pago.EsAutomatico);
    }

    // ---------- RenovarHasta (deudas recurrentes; vencimiento 15/12/2026) ----------

    private static Deuda NuevaRecurrente(decimal montoTotal = 8000m, DateOnly? vence = null) =>
        Deuda.Crear(UsuarioId, "Streaming", TipoDeuda.Suscripcion, montoTotal, vence ?? Vencimiento, esRecurrente: true, categoriaId: CategoriasPrueba.Servicios.Id);

    [Fact]
    public void RenovarHasta_NoRecurrente_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() => NuevaDeuda().RenovarHasta(Vencimiento));
    }

    [Fact]
    public void RenovarHasta_AntesDelVencimiento_NoCambiaNada()
    {
        var deuda = NuevaRecurrente();

        Assert.Empty(deuda.RenovarHasta(Vencimiento.AddDays(-1)));
        Assert.Equal(Vencimiento, deuda.FechaVencimiento);
        Assert.Equal(8000m, deuda.MontoPendiente);
    }

    [Fact]
    public void RenovarHasta_ElDiaDelVencimiento_PagaAutomaticoYAbreElMesSiguiente()
    {
        var deuda = NuevaRecurrente();

        var pago = Assert.Single(deuda.RenovarHasta(Vencimiento));

        Assert.True(pago.EsAutomatico);
        Assert.Equal(8000m, pago.Monto);
        Assert.Equal(Vencimiento, pago.Fecha); // el cargo se registra en su fecha de vencimiento
        Assert.Equal(new DateOnly(2027, 1, 15), deuda.FechaVencimiento);
        Assert.Equal(8000m, deuda.MontoPendiente);
        Assert.Equal(EstadoPago.AlDia, deuda.CalcularEstado(Vencimiento));
    }

    [Fact]
    public void RenovarHasta_PagoParcial_SoloCobraElResto()
    {
        var deuda = NuevaRecurrente();
        deuda.RegistrarPago(3000m, Vencimiento.AddDays(-2));

        Assert.Equal(5000m, Assert.Single(deuda.RenovarHasta(Vencimiento)).Monto);
    }

    [Fact]
    public void RenovarHasta_YaPagadaAMano_RenuevaSinPagoDoble()
    {
        var deuda = NuevaRecurrente();
        deuda.RegistrarPago(8000m, Vencimiento.AddDays(-2));

        Assert.Empty(deuda.RenovarHasta(Vencimiento));
        Assert.Equal(new DateOnly(2027, 1, 15), deuda.FechaVencimiento);
        Assert.Equal(8000m, deuda.MontoPendiente);
        Assert.Single(deuda.Pagos); // solo el pago manual
    }

    [Fact]
    public void RenovarHasta_TresPeriodosAtrasados_GeneraUnPagoPorPeriodo()
    {
        var deuda = NuevaRecurrente();

        var pagos = deuda.RenovarHasta(new DateOnly(2027, 2, 20));

        Assert.Equal(
            new[] { new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 15), new DateOnly(2027, 2, 15) },
            pagos.Select(p => p.Fecha));
        Assert.Equal(new DateOnly(2027, 3, 15), deuda.FechaVencimiento);
    }

    [Fact]
    public void RenovarHasta_DosVecesElMismoDia_NoDuplica()
    {
        var deuda = NuevaRecurrente();
        deuda.RenovarHasta(Vencimiento);

        Assert.Empty(deuda.RenovarHasta(Vencimiento));
        Assert.Single(deuda.Pagos);
    }

    [Fact]
    public void RenovarHasta_FinDeMes_SeAjustaAlUltimoDiaDelMesSiguiente()
    {
        var deuda = NuevaRecurrente(vence: new DateOnly(2027, 1, 31));

        deuda.RenovarHasta(new DateOnly(2027, 1, 31));

        Assert.Equal(new DateOnly(2027, 2, 28), deuda.FechaVencimiento);
    }

    // ---------- PorcentajePagado ----------

    [Theory]
    [InlineData(100, 0, 0)]
    [InlineData(100, 100, 100)]
    [InlineData(162500, 97500, 60)]
    [InlineData(3, 1, 33.33)]    // 33.333... se redondea a dos decimales
    [InlineData(3, 2, 66.67)]    // 66.666... sube
    [InlineData(8, 1, 12.5)]
    public void PorcentajePagado_RedondeaADosDecimales(decimal total, decimal pagado, decimal esperado)
    {
        var deuda = NuevaDeuda(total);
        if (pagado > 0)
            deuda.RegistrarPago(pagado, Vencimiento);

        Assert.Equal(esperado, deuda.PorcentajePagado());
    }

    // ---------- CalcularEstado (vencimiento: 15/12/2026, aviso: 7 días) ----------

    [Theory]
    [InlineData(2026, 12, 7, EstadoPago.AlDia)]      // faltan 8 días: fuera del aviso
    [InlineData(2026, 12, 8, EstadoPago.Pendiente)]  // faltan 7 días: entra al aviso
    [InlineData(2026, 12, 15, EstadoPago.Pendiente)] // vence hoy: todavía no está atrasada
    [InlineData(2026, 12, 16, EstadoPago.Atrasado)]  // un día después del vencimiento
    [InlineData(2027, 1, 20, EstadoPago.Atrasado)]   // cambio de año
    public void CalcularEstado_ConSaldo_DependeDeLosDiasParaVencer(int anio, int mes, int dia, EstadoPago esperado)
    {
        Assert.Equal(esperado, NuevaDeuda().CalcularEstado(new DateOnly(anio, mes, dia)));
    }

    [Fact]
    public void CalcularEstado_PagadaYVencida_EstaAlDia()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(100m, Vencimiento);

        Assert.Equal(EstadoPago.AlDia, deuda.CalcularEstado(Vencimiento.AddDays(30)));
    }

    [Fact]
    public void CalcularEstado_PagoParcial_NoCambiaElEstadoAtrasado()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(99.99m, Vencimiento);

        Assert.Equal(EstadoPago.Atrasado, deuda.CalcularEstado(Vencimiento.AddDays(1)));
    }

    // ---------- Categoría ----------

    [Fact]
    public void Crear_SinCategoria_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(UsuarioId, "Tarjeta", TipoDeuda.Otro, 10m, Vencimiento, false, Guid.Empty));
    }

    [Fact]
    public void Crear_ConCategoria_LaGuarda()
    {
        Assert.Equal(CategoriasPrueba.Servicios.Id, NuevaDeuda().CategoriaId);
    }

    // ---------- Editar ----------

    private static readonly DateOnly HoyEdicion = new(2026, 12, 4);

    [Fact]
    public void Editar_SubeElTotal_ElSaldoEsTotalNuevoMenosLoPagado()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(30m, HoyEdicion);

        deuda.Editar("Visa", TipoDeuda.TarjetaCredito, CategoriasPrueba.Servicios.Id, 150m, Vencimiento, false, HoyEdicion);

        Assert.Equal(150m, deuda.MontoTotal);
        Assert.Equal(120m, deuda.MontoPendiente);
        Assert.Equal("Visa", deuda.Nombre);
        Assert.Single(deuda.Pagos); // el historial no cambia
    }

    [Fact]
    public void Editar_TotalIgualALoPagado_QuedaSinSaldo()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(30m, HoyEdicion);

        deuda.Editar("Tarjeta", TipoDeuda.TarjetaCredito, CategoriasPrueba.Servicios.Id, 30m, Vencimiento, false, HoyEdicion);

        Assert.Equal(0m, deuda.MontoPendiente);
    }

    [Fact]
    public void Editar_TotalMenorQueLoPagado_LanzaReglaNegocioYNoCambiaNada()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(30m, HoyEdicion);

        Assert.Throws<ReglaNegocioException>(() =>
            deuda.Editar("Tarjeta", TipoDeuda.TarjetaCredito, CategoriasPrueba.Servicios.Id, 29.99m, Vencimiento, false, HoyEdicion));
        Assert.Equal(100m, deuda.MontoTotal);
        Assert.Equal(70m, deuda.MontoPendiente);
    }

    [Fact]
    public void Editar_PasaARecurrenteConVencimientoPasado_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda();

        Assert.Throws<ReglaNegocioException>(() =>
            deuda.Editar("Tarjeta", TipoDeuda.TarjetaCredito, CategoriasPrueba.Servicios.Id, 100m,
                HoyEdicion.AddDays(-1), esRecurrente: true, HoyEdicion));
        Assert.False(deuda.EsRecurrente);
    }

    [Fact]
    public void Editar_SinCategoria_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            NuevaDeuda().Editar("Tarjeta", TipoDeuda.TarjetaCredito, Guid.Empty, 100m, Vencimiento, false, HoyEdicion));
    }

    // ---------- Desactivar y reactivar ----------

    [Fact]
    public void Desactivar_DeudaActiva_QuedaInactivaConSuHistorial()
    {
        var deuda = NuevaDeuda(100m);
        deuda.RegistrarPago(40m, HoyEdicion);

        deuda.Desactivar();

        Assert.False(deuda.EsActiva);
        Assert.Single(deuda.Pagos);
        Assert.Equal(60m, deuda.MontoPendiente);
    }

    [Fact]
    public void Desactivar_YaInactiva_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda();
        deuda.Desactivar();

        Assert.Throws<ReglaNegocioException>(() => deuda.Desactivar());
    }

    [Fact]
    public void RegistrarPago_DeudaInactiva_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda(100m);
        deuda.Desactivar();

        Assert.Throws<ReglaNegocioException>(() => deuda.RegistrarPago(10m, HoyEdicion));
        Assert.Empty(deuda.Pagos);
    }

    [Fact]
    public void Editar_DeudaInactiva_LanzaReglaNegocio()
    {
        var deuda = NuevaDeuda();
        deuda.Desactivar();

        Assert.Throws<ReglaNegocioException>(() =>
            deuda.Editar("Otra", TipoDeuda.Otro, CategoriasPrueba.Servicios.Id, 100m, Vencimiento, false, HoyEdicion));
    }

    [Fact]
    public void RenovarHasta_DeudaInactiva_NoGeneraPagos()
    {
        var deuda = NuevaRecurrente(50m, vence: new DateOnly(2026, 9, 10));
        deuda.Desactivar();

        Assert.Empty(deuda.RenovarHasta(HoyEdicion));
        Assert.Equal(new DateOnly(2026, 9, 10), deuda.FechaVencimiento);
    }

    [Fact]
    public void Reactivar_RecurrenteConVariosMesesEnPausa_NoCobraYAvanzaAlProximoVencimiento()
    {
        // Vencía el 10 de agosto; se reactiva el 4 de diciembre: agosto a noviembre no se cobran.
        var deuda = NuevaRecurrente(50m, vence: new DateOnly(2026, 8, 10));
        deuda.RegistrarPago(20m, new DateOnly(2026, 8, 1));
        deuda.Desactivar();

        deuda.Reactivar(HoyEdicion);

        Assert.True(deuda.EsActiva);
        Assert.Equal(new DateOnly(2026, 12, 10), deuda.FechaVencimiento);
        Assert.Equal(50m, deuda.MontoPendiente); // período nuevo con el saldo completo
        Assert.Single(deuda.Pagos);              // solo el pago manual de antes de la pausa
        Assert.DoesNotContain(deuda.Pagos, p => p.EsAutomatico);
    }

    [Fact]
    public void Reactivar_RecurrenteQueVenceHoy_QuedaParaElCargoDeHoy()
    {
        var deuda = NuevaRecurrente(50m, vence: new DateOnly(2026, 11, 4));
        deuda.Desactivar();

        deuda.Reactivar(HoyEdicion);

        Assert.Equal(HoyEdicion, deuda.FechaVencimiento); // la tarea la cobra en su próximo ciclo
        Assert.Equal(50m, deuda.MontoPendiente);
    }

    [Fact]
    public void Reactivar_RecurrenteSinVencer_QuedaIgual()
    {
        var deuda = NuevaRecurrente(50m, vence: new DateOnly(2026, 12, 20));
        deuda.RegistrarPago(20m, HoyEdicion);
        deuda.Desactivar();

        deuda.Reactivar(HoyEdicion);

        Assert.Equal(new DateOnly(2026, 12, 20), deuda.FechaVencimiento);
        Assert.Equal(30m, deuda.MontoPendiente);
    }

    [Fact]
    public void Reactivar_NoRecurrenteVencida_QuedaTalComoEstaba()
    {
        var deuda = Deuda.Crear(UsuarioId, "Préstamo", TipoDeuda.Prestamo, 100m, new DateOnly(2026, 8, 10),
            esRecurrente: false, categoriaId: CategoriasPrueba.Servicios.Id);
        deuda.RegistrarPago(25m, new DateOnly(2026, 8, 1));
        deuda.Desactivar();

        deuda.Reactivar(HoyEdicion);

        Assert.True(deuda.EsActiva);
        Assert.Equal(new DateOnly(2026, 8, 10), deuda.FechaVencimiento);
        Assert.Equal(75m, deuda.MontoPendiente);
    }

    [Fact]
    public void Reactivar_YaActiva_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() => NuevaDeuda().Reactivar(HoyEdicion));
    }

    [Fact]
    public void Editar_RecurrenteConCargoPendiente_LanzaReglaNegocioYNoPierdeElCargo()
    {
        // Vencía el 1 de diciembre y la tarea aún no la renovó (por ejemplo, el API estuvo caído).
        var deuda = NuevaRecurrente(50m, vence: new DateOnly(2026, 12, 1));

        Assert.Throws<ReglaNegocioException>(() =>
            deuda.Editar("Streaming", TipoDeuda.Suscripcion, CategoriasPrueba.Servicios.Id, 50m,
                new DateOnly(2027, 1, 1), esRecurrente: true, HoyEdicion));
        Assert.Equal(new DateOnly(2026, 12, 1), deuda.FechaVencimiento);
        Assert.Single(deuda.RenovarHasta(HoyEdicion)); // el cargo de diciembre sigue pendiente
    }

    [Fact]
    public void Editar_RecurrenteQueVenceHoy_SePermite()
    {
        var deuda = NuevaRecurrente(50m, vence: HoyEdicion);

        deuda.Editar("Streaming", TipoDeuda.Suscripcion, CategoriasPrueba.Servicios.Id, 60m, HoyEdicion, true, HoyEdicion);

        Assert.Equal(60m, deuda.MontoPendiente); // la tarea cobrará hoy el monto nuevo
    }
}
