using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Metas;
using Norte.DA.Contexto;

namespace Norte.DA;

public class MetaAhorroDA : IMetaAhorroDA
{
    private readonly NorteDbContext _contexto;

    public MetaAhorroDA(NorteDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<MetaAhorro>> ListarAsync(
        Guid usuarioId)
    {
        return await _contexto.MetasAhorro
            .AsNoTracking()
            .Include(m => m.Aportes)
            .Where(m => m.UsuarioId == usuarioId)
            .OrderBy(m => m.FechaLimite)
            .ThenBy(m => m.Nombre)
            .ToListAsync();
    }

    public async Task<MetaAhorro?> ObtenerParaEditarAsync(
        Guid usuarioId, Guid id)
    {
        return await _contexto.MetasAhorro
            .Include(m => m.Aportes)
            .FirstOrDefaultAsync(m =>
                m.UsuarioId == usuarioId && m.Id == id);
    }

    public async Task AgregarAsync(MetaAhorro meta)
    {
        _contexto.MetasAhorro.Add(meta);
        await _contexto.SaveChangesAsync();
    }

    public async Task GuardarCambiosAsync()
    {
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException(
                "La meta cambió mientras se modificaba. Volvé a intentarlo.");
        }
    }

    public async Task RegistrarAporteAsync(
        MetaAhorro meta, AporteMeta aporte)
    {
        _contexto.AportesMeta.Add(aporte);

        _contexto.Entry(meta)
            .Property(m => m.Nombre)
            .IsModified = true;

        await GuardarCambiosAsync();
    }

    public async Task EliminarAsync(MetaAhorro meta)
    {
        _contexto.MetasAhorro.Remove(meta);
        await GuardarCambiosAsync();
    }
}