using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Abstracciones.Reglas;

namespace Norte.Flujo;

/// <summary>
/// Casos de uso de deudas: valida, deja que la entidad aplique sus reglas, guarda con el DA y
/// devuelve DTOs con el estado calculado para la fecha de hoy.
/// </summary>
public class DeudaFlujo : IDeudaFlujo
{
    private readonly IDeudaDA _deudaDA;
    private readonly IReglaMontoPositivo _reglaMonto;
    private readonly TimeProvider _reloj;

    public DeudaFlujo(IDeudaDA deudaDA, IReglaMontoPositivo reglaMonto, TimeProvider reloj)
    {
        _deudaDA = deudaDA;
        _reglaMonto = reglaMonto;
        _reloj = reloj;
    }

    public async Task<DeudaRespuestaDto> CrearAsync(Guid usuarioId, DeudaSolicitudDto solicitud)
    {
        var montoTotal = solicitud.MontoTotal ?? 0m;
        ValidarMonto(montoTotal, "El monto total");

        // Una recurrente con vencimiento pasado haría que la tarea en segundo plano generara un
        // pago automático por cada mes atrasado. Vencer hoy sí se permite.
        var hoy = Hoy();
        var fechaVencimiento = solicitud.FechaVencimiento ?? default;
        if (solicitud.EsRecurrente && fechaVencimiento < hoy)
            throw new ReglaNegocioException(
                "Una deuda recurrente no puede registrarse ya vencida: indique el próximo vencimiento.");

        var deuda = Deuda.Crear(usuarioId, solicitud.Nombre, solicitud.Tipo ?? default,
            montoTotal, fechaVencimiento, solicitud.EsRecurrente);
        await _deudaDA.AgregarAsync(deuda);
        return ADto(deuda, hoy);
    }

    public async Task<IReadOnlyList<DeudaRespuestaDto>> ListarAsync(Guid usuarioId)
    {
        var hoy = Hoy();
        var deudas = await _deudaDA.ListarAsync(usuarioId);
        return deudas.Select(d => ADto(d, hoy)).ToList();
    }

    public async Task<DeudaRespuestaDto> RegistrarPagoAsync(Guid usuarioId, Guid deudaId, PagoSolicitudDto solicitud)
    {
        var monto = solicitud.Monto ?? 0m;
        ValidarMonto(monto, "El monto del pago");

        var hoy = Hoy();
        var fecha = solicitud.Fecha ?? hoy;
        if (fecha > hoy)
            throw new ReglaNegocioException("La fecha del pago no puede ser futura.");

        var deuda = await _deudaDA.ObtenerParaPagarAsync(usuarioId, deudaId)
            ?? throw new RecursoNoEncontradoException("la deuda", deudaId);

        // La entidad descuenta el saldo y crea el pago; el DA guarda ambos en una transacción.
        var pago = deuda.RegistrarPago(monto, fecha);
        await _deudaDA.GuardarPagoAsync(pago);
        return ADto(deuda, hoy);
    }

    private void ValidarMonto(decimal monto, string queMonto)
    {
        if (!_reglaMonto.EsValido(monto))
            throw new ReglaNegocioException($"{queMonto} debe ser mayor que cero y tener como máximo dos decimales.");
    }

    private DateOnly Hoy() => DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime);

    private static DeudaRespuestaDto ADto(Deuda deuda, DateOnly hoy) =>
        new(deuda.Id, deuda.Nombre, deuda.Tipo, deuda.MontoTotal, deuda.MontoPendiente,
            deuda.PorcentajePagado(), deuda.FechaVencimiento, deuda.EsRecurrente, deuda.CalcularEstado(hoy));
}
