using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.DA.Contexto;
using Npgsql;

namespace Norte.DA;

/// <summary>
/// Presupuestos del usuario. Usa el contexto de la solicitud (como CategoriaDA): este DA
/// nunca se consulta dos veces en paralelo. Todas las consultas filtran por UsuarioId.
/// </summary>
public class PresupuestoDA : IPresupuestoDA
{
    private readonly NorteDbContext _contexto;

    public PresupuestoDA(NorteDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Presupuesto>> ListarDelMesAsync(Guid usuarioId, int anio, int mes) =>
        await _contexto.Presupuestos.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes)
            .ToListAsync();

    // Sin AsNoTracking: el Flujo cambia el límite y EF detecta el cambio al guardar.
    public async Task<Presupuesto?> ObtenerParaEditarAsync(Guid usuarioId, Guid categoriaId, int anio, int mes) =>
        await _contexto.Presupuestos.FirstOrDefaultAsync(p =>
            p.UsuarioId == usuarioId && p.CategoriaId == categoriaId && p.Anio == anio && p.Mes == mes);

    public async Task AgregarAsync(Presupuesto presupuesto)
    {
        _contexto.Presupuestos.Add(presupuesto);
        try
        {
            await _contexto.SaveChangesAsync();
        }
        // Dos solicitudes simultáneas pueden no encontrar presupuesto y crear los dos; el
        // índice único (usuario, categoría, año, mes) de PostgreSQL detiene al segundo (riesgo 6).
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoException("Ya existe un presupuesto para esa categoría en ese mes.");
        }
    }

    public async Task GuardarCambiosAsync()
    {
        try
        {
            await _contexto.SaveChangesAsync();
        }
        // Paradigma concurrente: concurrencia optimista con xmin. Si otra solicitud cambió el
        // presupuesto después de leerlo, la versión ya no coincide y no se pisa su cambio.
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException("El presupuesto cambió mientras se editaba. Vuelva a intentarlo.");
        }
    }
}
