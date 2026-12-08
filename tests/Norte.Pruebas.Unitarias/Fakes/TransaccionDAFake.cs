using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>
/// DA en memoria para el Flujo de movimientos. Filtra por usuario y aplica los mismos filtros
/// que el DA real; ObtenerParaEditarAsync devuelve la misma instancia (como EF con seguimiento).
/// </summary>
public class TransaccionDAFake : ITransaccionDA
{
    public List<Transaccion> Transacciones { get; }

    /// <summary>Cuántas veces el Flujo pidió guardar cambios de un movimiento existente.</summary>
    public int GuardarCambiosLlamadas { get; private set; }

    public TransaccionDAFake(params Transaccion[] transacciones)
    {
        Transacciones = transacciones.ToList();
    }

    public Task<IReadOnlyList<Transaccion>> ListarAsync(
        Guid usuarioId, DateOnly? desde, DateOnly? hasta, Guid? categoriaId, TipoMovimiento? tipo) =>
        Task.FromResult<IReadOnlyList<Transaccion>>(
            Transacciones
                .Where(t => t.UsuarioId == usuarioId)
                .Where(t => desde is null || t.Fecha >= desde.Value)
                .Where(t => hasta is null || t.Fecha <= hasta.Value)
                .Where(t => categoriaId is null || t.CategoriaId == categoriaId.Value)
                .Where(t => tipo is null || t.Tipo == tipo.Value)
                .OrderByDescending(t => t.Fecha)
                .ThenByDescending(t => t.FechaRegistroUtc)
                .ToList());

    public Task<Transaccion?> ObtenerParaEditarAsync(Guid usuarioId, Guid id) =>
        Task.FromResult(Transacciones.FirstOrDefault(t => t.UsuarioId == usuarioId && t.Id == id));

    public Task AgregarAsync(Transaccion transaccion)
    {
        Transacciones.Add(transaccion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync()
    {
        GuardarCambiosLlamadas++;
        return Task.CompletedTask;
    }

    public Task EliminarAsync(Transaccion transaccion)
    {
        Transacciones.Remove(transaccion);
        return Task.CompletedTask;
    }
}
