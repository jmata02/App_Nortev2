using Norte.Abstracciones.Modelo.Presupuestos;

namespace Norte.Abstracciones.DA;

/// <summary>Acceso a la tabla presupuestos. Todo se filtra por el usuario.</summary>
public interface IPresupuestoDA
{
    /// <summary>Solo lectura (sin seguimiento de cambios).</summary>
    Task<IReadOnlyList<Presupuesto>> ListarDelMesAsync(Guid usuarioId, int anio, int mes);

    /// <summary>Con seguimiento de cambios, para modificarlo y luego llamar a GuardarCambiosAsync.</summary>
    Task<Presupuesto?> ObtenerParaEditarAsync(Guid usuarioId, Guid categoriaId, int anio, int mes);

    /// <summary>Guarda el presupuesto. Lanza ConflictoException si ya existe uno para esa categoría y mes.</summary>
    Task AgregarAsync(Presupuesto presupuesto);

    /// <summary>Lanza ConflictoException si otra persona lo cambió mientras se editaba.</summary>
    Task GuardarCambiosAsync();
}
