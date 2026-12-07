namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>
/// Un abono a una deuda. Solo se crea desde <see cref="Deuda.RegistrarPago"/>, para que
/// todo pago descuente el saldo de su deuda.
/// </summary>
public class PagoDeuda
{
    public Guid Id { get; private set; }
    public Guid DeudaId { get; private set; }
    public decimal Monto { get; private set; }
    public DateOnly Fecha { get; private set; }

    /// <summary>true si lo generó la tarea en segundo plano de pagos recurrentes.</summary>
    public bool EsAutomatico { get; private set; }

    // EF Core usa este constructor para leer pagos de la base.
    private PagoDeuda() { }

    internal static PagoDeuda Crear(Guid deudaId, decimal monto, DateOnly fecha, bool esAutomatico) => new()
    {
        Id = Guid.NewGuid(),
        DeudaId = deudaId,
        Monto = monto,
        Fecha = fecha,
        EsAutomatico = esAutomatico
    };
}
