using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Pruebas.Unitarias.Modelo;

public class DeudaPruebas
{
    private static readonly Guid UsuarioId = Guid.NewGuid();
    private static readonly DateOnly Vencimiento = new(2026, 12, 15);

    private static Deuda NuevaDeuda(decimal montoTotal = 100m) =>
        Deuda.Crear(UsuarioId, "Tarjeta", TipoDeuda.TarjetaCredito, montoTotal, Vencimiento, esRecurrente: false);

    // ---------- Crear ----------

    [Fact]
    public void Crear_DatosValidos_SaldoIgualAlTotalYSinPagos()
    {
        var deuda = Deuda.Crear(UsuarioId, "  Préstamo  ", TipoDeuda.Prestamo, 2500.50m, Vencimiento, true);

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
            Deuda.Crear(UsuarioId, " ", TipoDeuda.Otro, 10m, Vencimiento, false));
    }

    [Fact]
    public void Crear_SinUsuario_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(Guid.Empty, "Tarjeta", TipoDeuda.Otro, 10m, Vencimiento, false));
    }

    [Fact]
    public void Crear_TipoInexistente_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Deuda.Crear(UsuarioId, "Tarjeta", (TipoDeuda)99, 10m, Vencimiento, false));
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
}
