using Microsoft.EntityFrameworkCore;
using Norte.Abstracciones.DA;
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

    public async Task<IReadOnlyList<Deuda>> ListarAsync(Guid usuarioId) =>
        await _contexto.Deudas.AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .OrderBy(d => d.FechaVencimiento)
            .ThenBy(d => d.Nombre)
            .ToListAsync();

    // Sin AsNoTracking: EF recuerda el xmin con que se leyó la deuda para compararlo al guardar.
    public async Task<Deuda?> ObtenerParaPagarAsync(Guid usuarioId, Guid deudaId) =>
        await _contexto.Deudas.FirstOrDefaultAsync(d => d.Id == deudaId && d.UsuarioId == usuarioId);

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

        // El UPDATE lleva "WHERE xmin = <versión leída>". Si otra solicitud pagó primero, no
        // actualiza ninguna fila, EF lanza DbUpdateConcurrencyException, la transacción se
        // revierte y el filtro del API responde 409 (riesgo 6).
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
    }
}
