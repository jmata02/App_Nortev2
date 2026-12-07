using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.DA.Contexto;

namespace Norte.DA;

/// <summary>
/// Acceso a datos de deudas. Paradigma concurrente: toda la E/S es async y el pago se
/// protege con concurrencia optimista (xmin) dentro de una transacción.
/// </summary>
public class DeudaDA : IDeudaDA
{
    private readonly NorteDbContext _contexto;

    public DeudaDA(NorteDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId, bool activas) =>
        await _contexto.Deudas.AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId && d.EsActiva == activas)
            .OrderBy(d => d.FechaVencimiento)
            .ThenBy(d => d.Nombre)
            .ToListAsync();

    // Sin AsNoTracking: EF recuerda el xmin con que se leyó la deuda para compararlo al guardar.
    public async Task<Deuda?> ObtenerParaModificarAsync(Guid usuarioId, Guid deudaId) =>
        await _contexto.Deudas.FirstOrDefaultAsync(d => d.Id == deudaId && d.UsuarioId == usuarioId);

    public async Task<IReadOnlyList<PagoDeuda>?> ListarPagosAsync(Guid usuarioId, Guid deudaId)
    {
        // Primero se confirma que la deuda es del usuario: así otra persona recibe 404 y no una
        // lista vacía que delataría que la deuda existe.
        var esDelUsuario = await _contexto.Deudas
            .AnyAsync(d => d.Id == deudaId && d.UsuarioId == usuarioId);
        if (!esDelUsuario)
            return null;

        // PagoDeuda no guarda la hora: entre pagos del mismo día se desempata por Id solo para que
        // el orden sea siempre el mismo (no indica cuál fue primero).
        return await _contexto.PagosDeuda.AsNoTracking()
            .Where(p => p.DeudaId == deudaId)
            .OrderByDescending(p => p.Fecha)
            .ThenBy(p => p.Id)
            .ToListAsync();
    }

    public async Task AgregarAsync(Deuda deuda)
    {
        _contexto.Deudas.Add(deuda);
        await _contexto.SaveChangesAsync();
    }

    public async Task GuardarPagoAsync(PagoDeuda pago)
    {
        // El INSERT del pago y el UPDATE del saldo se confirman juntos o no se guarda ninguno.
        // Un solo SaveChanges ya sería atómico; la transacción se deja explícita para que se vea
        // y para que siga valiendo si después se guarda en más de un paso.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        // El pago se agrega explícitamente: trae su Id desde la entidad y, si EF lo descubriera
        // solo por la lista de pagos, lo tomaría como un pago existente.
        _contexto.PagosDeuda.Add(pago);

        try
        {
            // Concurrencia optimista: el UPDATE lleva "WHERE xmin = <versión leída>". Si otra
            // solicitud pagó primero, el xmin ya cambió, no se actualiza ninguna fila y EF lanza
            // DbUpdateConcurrencyException. La transacción se revierte al salir sin Commit.
            await _contexto.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Se traduce a una excepción del dominio: el filtro del API responde 409 (riesgo 6).
            throw new ConflictoException(
                "La deuda cambió mientras se registraba el pago (otro pago llegó al mismo tiempo). " +
                "Su pago no se registró: revise el saldo actual e intente de nuevo.");
        }
    }

    public async Task GuardarCambiosAsync(Deuda deuda)
    {
        try
        {
            // Mismo "WHERE xmin = <versión leída>" que en el pago: si un pago o el cargo
            // automático entró entre la lectura y este guardado, no se actualiza nada.
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException(
                "La deuda cambió mientras se guardaba (llegó un pago o el cargo automático). " +
                "Su cambio no se guardó: revise los datos actuales e intente de nuevo.");
        }
    }
}
