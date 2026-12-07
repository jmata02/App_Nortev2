using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Abstracciones.DA;

public interface IDeudaDA
{
    /// <summary>Deudas activas o inactivas del usuario, solo para leer, ordenadas por vencimiento.</summary>
    Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId, bool activas);

    /// <summary>
    /// La deuda del usuario lista para modificarse (con seguimiento de cambios), o null si no
    /// existe o es de otro usuario.
    /// </summary>
    Task<Deuda?> ObtenerParaModificarAsync(Guid usuarioId, Guid deudaId);

    Task AgregarAsync(Deuda deuda);

    /// <summary>
    /// Pagos de la deuda, solo para leer, del más reciente al más antiguo; null si la deuda no
    /// existe o es de otro usuario (activa o inactiva, da igual).
    /// </summary>
    Task<IReadOnlyList<PagoDeuda>?> ListarPagosAsync(Guid usuarioId, Guid deudaId);

    /// <summary>
    /// Guarda el pago y el nuevo saldo de su deuda (obtenida con ObtenerParaModificarAsync) en una
    /// sola transacción. Si otra solicitud cambió la deuda después de leerla, lanza
    /// ConflictoException (409) y no guarda nada.
    /// </summary>
    Task GuardarPagoAsync(PagoDeuda pago);

    /// <summary>
    /// Guarda los cambios de una deuda obtenida con ObtenerParaModificarAsync. Si otra solicitud
    /// la cambió después de leerla, lanza ConflictoException (409) y no guarda nada.
    /// </summary>
    Task GuardarCambiosAsync(Deuda deuda);
}
