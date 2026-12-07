using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Metas;

namespace Norte.Pruebas.Unitarias.Modelo;

public class MetaAhorroPruebas
{
    private static readonly Guid Usuario = Guid.NewGuid();
    private static readonly DateOnly FechaLimite = new(2027, 6, 30);
    private static readonly DateOnly FechaAporte = new(2026, 12, 4);

    private static MetaAhorro CrearMeta() =>
        MetaAhorro.Crear(
            Usuario,
            "Viaje",
            100000m,
            FechaLimite);

    [Fact]
    public void Crear_DatosValidos_RegistraMeta()
    {
        var meta = CrearMeta();

        Assert.NotEqual(Guid.Empty, meta.Id);
        Assert.Equal(Usuario, meta.UsuarioId);
        Assert.Equal("Viaje", meta.Nombre);
        Assert.Equal(100000m, meta.MontoObjetivo);
        Assert.Equal(FechaLimite, meta.FechaLimite);
        Assert.Empty(meta.Aportes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    [InlineData(100.125)]
    public void Crear_MontoInvalido_LanzaReglaNegocio(double monto)
    {
        Assert.Throws<ReglaNegocioException>(() =>
            MetaAhorro.Crear(
                Usuario,
                "Viaje",
                (decimal)monto,
                FechaLimite));
    }

    [Fact]
    public void Crear_NombreVacio_LanzaReglaNegocio()
    {
        Assert.Throws<ReglaNegocioException>(() =>
            MetaAhorro.Crear(
                Usuario,
                "",
                100000m,
                FechaLimite));
    }

    [Fact]
    public void RegistrarAporte_MontoValido_AgregaAporte()
    {
        var meta = CrearMeta();

        var aporte = meta.RegistrarAporte(
            25000m, FechaAporte);

        Assert.Single(meta.Aportes);
        Assert.Equal(meta.Id, aporte.MetaAhorroId);
        Assert.Equal(25000m, aporte.Monto);
        Assert.Equal(25000m, meta.MontoAhorrado());
        Assert.Equal(25m, meta.PorcentajeAvance());
        Assert.False(meta.EstaCompletada());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    [InlineData(100.125)]
    public void RegistrarAporte_MontoInvalido_NoAgregaAporte(double monto)
    {
        var meta = CrearMeta();

        Assert.Throws<ReglaNegocioException>(() =>
            meta.RegistrarAporte(
                (decimal)monto, FechaAporte));

        Assert.Empty(meta.Aportes);
    }

    [Fact]
    public void MontoAhorrado_VariosAportes_SumaLosMontos()
    {
        var meta = CrearMeta();

        meta.RegistrarAporte(10000.50m, FechaAporte);
        meta.RegistrarAporte(15000.25m, FechaAporte);

        Assert.Equal(25000.75m, meta.MontoAhorrado());
    }

    [Fact]
    public void PorcentajeAvance_SinAportes_DevuelveCero()
    {
        var meta = CrearMeta();

        Assert.Equal(0m, meta.PorcentajeAvance());
        Assert.False(meta.EstaCompletada());
    }

    [Fact]
    public void EstaCompletada_AlcanzaMontoObjetivo_DevuelveTrue()
    {
        var meta = CrearMeta();

        meta.RegistrarAporte(60000m, FechaAporte);
        meta.RegistrarAporte(40000m, FechaAporte);

        Assert.Equal(100m, meta.PorcentajeAvance());
        Assert.True(meta.EstaCompletada());
    }

    [Fact]
    public void EstaCompletada_SuperaMontoObjetivo_DevuelveTrue()
    {
        var meta = CrearMeta();

        meta.RegistrarAporte(125000m, FechaAporte);

        Assert.Equal(125m, meta.PorcentajeAvance());
        Assert.True(meta.EstaCompletada());
    }

    [Fact]
    public void Editar_DatosValidos_ConservaLosAportes()
    {
        var meta = CrearMeta();
        var id = meta.Id;

        meta.RegistrarAporte(25000m, FechaAporte);

        meta.Editar(
            "Vacaciones",
            200000m,
            new DateOnly(2027, 10, 31));

        Assert.Equal(id, meta.Id);
        Assert.Equal(Usuario, meta.UsuarioId);
        Assert.Equal("Vacaciones", meta.Nombre);
        Assert.Equal(200000m, meta.MontoObjetivo);
        Assert.Equal(25000m, meta.MontoAhorrado());
        Assert.Equal(12.50m, meta.PorcentajeAvance());
    }

    [Fact]
    public void Editar_MontoInvalido_ConservaDatosOriginales()
    {
        var meta = CrearMeta();

        Assert.Throws<ReglaNegocioException>(() =>
            meta.Editar("Vacaciones", -100m, FechaLimite));

        Assert.Equal("Viaje", meta.Nombre);
        Assert.Equal(100000m, meta.MontoObjetivo);
    }
}