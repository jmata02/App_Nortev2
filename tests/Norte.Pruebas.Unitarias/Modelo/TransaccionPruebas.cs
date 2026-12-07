using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;

namespace Norte.Pruebas.Unitarias.Modelo;

public class TransaccionPruebas
{
    private static readonly Guid Usuario = Guid.NewGuid();
    private static readonly Guid Categoria = Guid.NewGuid();
    private static readonly DateOnly Fecha = new(2026, 12, 4);

    [Fact]
    public void Crear_DatosValidos_RegistraMovimiento()
    {
        var transaccion = Transaccion.Crear(
            Usuario,
            Categoria,
            TipoMovimiento.Gasto,
            15000m,
            Fecha,
            "Alimentación",
            DateTime.UtcNow);

        Assert.NotEqual(Guid.Empty, transaccion.Id);
        Assert.Equal(Usuario, transaccion.UsuarioId);
        Assert.Equal(15000m, transaccion.Monto);
        Assert.Equal(TipoMovimiento.Gasto, transaccion.Tipo);
        Assert.Equal("Alimentación", transaccion.Descripcion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public void Crear_MontoInvalido_LanzaReglaNegocio(double monto)
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Transaccion.Crear(
                Usuario,
                Categoria,
                TipoMovimiento.Gasto,
                (decimal)monto,
                Fecha,
                null,
                DateTime.UtcNow));
    }

    [Fact]
    public void Crear_MontoConTresDecimales_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Transaccion.Crear(
                Usuario,
                Categoria,
                TipoMovimiento.Gasto,
                100.125m,
                Fecha,
                null,
                DateTime.UtcNow));
    }

    [Fact]
    public void Editar_DatosValidos_ActualizaMovimiento()
    {
        var transaccion = Transaccion.Crear(
            Usuario,
            Categoria,
            TipoMovimiento.Gasto,
            5000m,
            Fecha,
            "Compra",
            DateTime.UtcNow);

        var id = transaccion.Id;

        transaccion.Editar(
            Categoria,
            TipoMovimiento.Gasto,
            7500m,
            Fecha,
            "Compra de supermercado");

        Assert.Equal(id, transaccion.Id);
        Assert.Equal(Usuario, transaccion.UsuarioId);
        Assert.Equal(7500m, transaccion.Monto);
        Assert.Equal("Compra de supermercado", transaccion.Descripcion);
    }

    [Fact]
    public void Editar_MontoInvalido_ConservaMontoOriginal()
    {
        var transaccion = Transaccion.Crear(
            Usuario,
            Categoria,
            TipoMovimiento.Gasto,
            5000m,
            Fecha,
            null,
            DateTime.UtcNow);

        Assert.Throws<ReglaNegocioException>(() =>
            transaccion.Editar(
                Categoria,
                TipoMovimiento.Gasto,
                -100m,
                Fecha,
                null));

        Assert.Equal(5000m, transaccion.Monto);
    }
}