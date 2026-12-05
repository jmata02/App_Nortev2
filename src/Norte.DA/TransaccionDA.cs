using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.DA.Contexto;

namespace Norte.DA;

public class TransaccionDA : ITransaccionDA
{
    private readonly NorteDbContext _contexto;

    public TransaccionDA(NorteDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Transaccion>> ListarAsync(
        Guid usuarioId,
        DateOnly? desde,
        DateOnly? hasta,
        Guid? categoriaId,
        TipoMovimiento? tipo)
    {
        var consulta = _contexto.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId);

        if (desde.HasValue)
            consulta = consulta.Where(t => t.Fecha >= desde.Value);

        if (hasta.HasValue)
            consulta = consulta.Where(t => t.Fecha <= hasta.Value);

        if (categoriaId.HasValue)
            consulta = consulta.Where(t => t.CategoriaId == categoriaId.Value);

        if (tipo.HasValue)
            consulta = consulta.Where(t => t.Tipo == tipo.Value);

        return await consulta
            .OrderByDescending(t => t.Fecha)
            .ThenByDescending(t => t.FechaRegistroUtc)
            .ToListAsync();
    }

    public async Task<Transaccion?> ObtenerParaEditarAsync(
        Guid usuarioId, Guid id)
    {
        return await _contexto.Transacciones
            .FirstOrDefaultAsync(t =>
                t.UsuarioId == usuarioId && t.Id == id);
    }

    public async Task AgregarAsync(Transaccion transaccion)
    {
        _contexto.Transacciones.Add(transaccion);
        await _contexto.SaveChangesAsync();
    }

    public async Task GuardarCambiosAsync()
    {
        await _contexto.SaveChangesAsync();
    }

    public async Task EliminarAsync(Transaccion transaccion)
    {
        _contexto.Transacciones.Remove(transaccion);
        await _contexto.SaveChangesAsync();
    }
}
