using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Movimientos;

/// <summary>
/// Un ingreso o gasto del usuario. Módulo Movimientos.
/// Responsable: Jessica. Paradigma orientado a objetos: agregar aquí el comportamiento
/// propio de la entidad (por ejemplo, validar que el monto sea positivo al crearla).
/// </summary>
public class Transaccion
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid CategoriaId { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public decimal Monto { get; private set; }
    public DateOnly Fecha { get; private set; }
    public string? Descripcion { get; private set; }
    public DateTime FechaRegistroUtc { get; private set; }

    private Transaccion() { }

    public static Transaccion Crear(
        Guid usuarioId,
        Guid categoriaId,
        TipoMovimiento tipo,
        decimal monto,
        DateOnly fecha,
        string? descripcion,
        DateTime fechaRegistroUtc)
    {
        if (usuarioId == Guid.Empty)
            throw new ReglaNegocioException("El usuario es obligatorio.");

        if (fechaRegistroUtc.Kind != DateTimeKind.Utc)
            throw new ReglaNegocioException("La fecha de registro debe estar en UTC.");

        var transaccion = new Transaccion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            FechaRegistroUtc = fechaRegistroUtc
        };

        transaccion.Editar(categoriaId, tipo, monto, fecha, descripcion);

        return transaccion;
    }

    public void Editar(
        Guid categoriaId,
        TipoMovimiento tipo,
        decimal monto,
        DateOnly fecha,
        string? descripcion)
    {
        if (categoriaId == Guid.Empty)
            throw new ReglaNegocioException("La categoría es obligatoria.");

        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("El tipo de movimiento no es válido.");

        if (monto <= 0 || monto > 9999999999999999.99m)
            throw new ReglaNegocioException("El monto no es válido.");

        if (decimal.Round(monto, 2) != monto)
            throw new ReglaNegocioException("El monto debe tener como máximo dos decimales.");

        if (fecha == default)
            throw new ReglaNegocioException("La fecha es obligatoria.");

        descripcion = string.IsNullOrWhiteSpace(descripcion)
            ? null
            : descripcion.Trim();

        if (descripcion?.Length > 250)
            throw new ReglaNegocioException("La descripción no puede superar los 250 caracteres.");

        CategoriaId = categoriaId;
        Tipo = tipo;
        Monto = monto;
        Fecha = fecha;
        Descripcion = descripcion;
    }
}