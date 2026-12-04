using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Abstracciones.DA;

public interface IDeudaDA
{
    /// <summary>Deudas del usuario, solo para leer, ordenadas por vencimiento.</summary>
    Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId);

    /// <summary>
    /// La deuda del usuario lista para modificarse (con seguimiento de cambios), o null si no
    /// existe o es de otro usuario.
    /// </summary>
    Task<Deuda?> ObtenerParaPagarAsync(Guid usuarioId, Guid deudaId);

    Task AgregarAsync(Deuda deuda);

    /// <summary>
    /// Guarda el pago y el nuevo saldo de su deuda (obtenida con ObtenerParaPagarAsync) en una
    /// sola transacción. Si otra solicitud cambió la deuda después de leerla, lanza
    /// ConflictoException (409) y no guarda nada.
    /// </summary>
    Task GuardarPagoAsync(PagoDeuda pago);
}
