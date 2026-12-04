namespace Norte.Abstracciones.DA;

/// <summary>
/// Acceso a datos de la tarea en segundo plano de pagos recurrentes. A diferencia de los demás
/// DA, no filtra por usuario: la tarea la ejecuta el sistema para todas las deudas recurrentes.
/// </summary>
public interface IPagoRecurrenteDA
{
    /// <summary>Ids de las deudas recurrentes cuyo vencimiento ya llegó (hoy o antes).</summary>
    Task<IReadOnlyList<Guid>> ListarPorRenovarAsync(DateOnly hoy, CancellationToken cancelacion);

    /// <summary>
    /// Renueva una deuda con su propio contexto (se puede llamar en paralelo) y devuelve cuántos
    /// pagos automáticos generó. Si la deuda cambió al mismo tiempo, devuelve 0 sin guardar: el
    /// siguiente ciclo la vuelve a intentar.
    /// </summary>
    Task<int> RenovarAsync(Guid deudaId, DateOnly hoy, CancellationToken cancelacion);
}
