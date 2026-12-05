using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;

namespace Norte.Abstracciones.DA;

public interface ITransaccionDA
{
    Task<IReadOnlyList<Transaccion>> ListarAsync(
        Guid usuarioId,
        DateOnly? desde,
        DateOnly? hasta,
        Guid? categoriaId,
        TipoMovimiento? tipo);

    Task<Transaccion?> ObtenerParaEditarAsync(
        Guid usuarioId,
        Guid id);

    Task AgregarAsync(Transaccion transaccion);

    Task GuardarCambiosAsync();

    Task EliminarAsync(Transaccion transaccion);
}