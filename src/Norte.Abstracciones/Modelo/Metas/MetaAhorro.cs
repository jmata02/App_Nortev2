using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Metas;

/// <summary>
/// Objetivo de ahorro con monto y fecha límite. Módulo Metas de ahorro.
/// Responsable: Jessica. Agregar aquí el comportamiento: RegistrarAporte(monto),
/// MontoAhorrado y EstaCompletada.
/// </summary>

public class MetaAhorro
{
    private readonly List<AporteMeta> _aportes = new();

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public decimal MontoObjetivo { get; private set; }
    public DateOnly FechaLimite { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<AporteMeta> Aportes =>
        _aportes.AsReadOnly();

    private MetaAhorro() { }

    public static MetaAhorro Crear(
        Guid usuarioId,
        string nombre,
        decimal montoObjetivo,
        DateOnly fechaLimite)
    {
        if (usuarioId == Guid.Empty)
            throw new ReglaNegocioException("El usuario es obligatorio.");

        var meta = new MetaAhorro
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId
        };

        meta.Editar(nombre, montoObjetivo, fechaLimite);

        return meta;
    }

    public void Editar(
        string nombre,
        decimal montoObjetivo,
        DateOnly fechaLimite)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre de la meta es obligatorio.");

        nombre = nombre.Trim();

        if (nombre.Length > 100)
            throw new ReglaNegocioException(
                "El nombre no puede superar los 100 caracteres.");

        if (montoObjetivo <= 0m ||
            montoObjetivo > 9999999999999999.99m ||
            decimal.Round(montoObjetivo, 2) != montoObjetivo)
            throw new ReglaNegocioException(
                "El monto objetivo debe ser mayor que cero y tener como máximo dos decimales.");

        if (fechaLimite == default)
            throw new ReglaNegocioException("La fecha límite es obligatoria.");

        Nombre = nombre;
        MontoObjetivo = montoObjetivo;
        FechaLimite = fechaLimite;
    }

    public AporteMeta RegistrarAporte(decimal monto, DateOnly fecha)
    {
        var aporte = AporteMeta.Crear(Id, monto, fecha);

        _aportes.Add(aporte);

        return aporte;
    }

    public decimal MontoAhorrado()
    {
        return _aportes.Sum(a => a.Monto);
    }

    public decimal PorcentajeAvance()
    {
        // Se corta hacia abajo (ToZero) en vez de redondear: así una meta a la que le falta
        // aunque sea un céntimo nunca muestra 100 % (999,99 de 1000 da 99,99 y no 100,00).
        return Math.Round(
            MontoAhorrado() / MontoObjetivo * 100m,
            2,
            MidpointRounding.ToZero);
    }

    public bool EstaCompletada()
    {
        return MontoAhorrado() >= MontoObjetivo;
    }
}