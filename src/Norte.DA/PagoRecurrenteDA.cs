using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
using Norte.DA.Contexto;

namespace Norte.DA;

/// <summary>
/// Paradigma concurrente: cada método crea su propio DbContext con IDbContextFactory. Un
/// DbContext no admite dos operaciones a la vez, así que esto es lo que permite que el
/// procesador renueve varias deudas en paralelo sin que se pisen.
/// </summary>
public class PagoRecurrenteDA : IPagoRecurrenteDA
{
    private readonly IDbContextFactory<NorteDbContext> _fabricaContextos;

    public PagoRecurrenteDA(IDbContextFactory<NorteDbContext> fabricaContextos)
    {
        _fabricaContextos = fabricaContextos;
    }

    public async Task<IReadOnlyList<Guid>> ListarPorRenovarAsync(DateOnly hoy, CancellationToken cancelacion)
    {
        await using var contexto = await _fabricaContextos.CreateDbContextAsync(cancelacion);
        return await contexto.Deudas.AsNoTracking()
            .Where(d => d.EsActiva && d.EsRecurrente && d.FechaVencimiento <= hoy)
            .Select(d => d.Id)
            .ToListAsync(cancelacion);
    }

    public async Task<int> RenovarAsync(Guid deudaId, DateOnly hoy, CancellationToken cancelacion)
    {
        await using var contexto = await _fabricaContextos.CreateDbContextAsync(cancelacion);

        // Con seguimiento: EF guarda el xmin leído para comparar al guardar.
        var deuda = await contexto.Deudas.FirstOrDefaultAsync(
            d => d.Id == deudaId && d.EsActiva && d.EsRecurrente && d.FechaVencimiento <= hoy, cancelacion);
        if (deuda is null)
            return 0; // otro ciclo, el usuario ya la dejó al día o la desactivó

        var pagos = deuda.RenovarHasta(hoy);
        // Los pagos se agregan explícitamente (traen su Id desde la entidad, ver DeudaDA).
        contexto.PagosDeuda.AddRange(pagos);

        try
        {
            // Un solo SaveChanges: los pagos y la deuda renovada se guardan juntos o nada.
            await contexto.SaveChangesAsync(cancelacion);
            return pagos.Count;
        }
        catch (DbUpdateConcurrencyException)
        {
            // El usuario pagó esta deuda en el mismo instante (cambió el xmin). No se guarda nada;
            // la deuda sigue vencida y el siguiente ciclo la renueva con el saldo correcto.
            return 0;
        }
    }
}
