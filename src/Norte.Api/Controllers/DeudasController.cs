using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.API;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Abstracciones.Servicios;

namespace Norte.Api.Controllers;

/// <summary>Deudas y pagos. Todo se filtra por el usuario del token.</summary>
[ApiController]
[Route("api/deudas")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class DeudasController : ControllerBase, IDeudasController
{
    private readonly IDeudaFlujo _deudaFlujo;
    private readonly IUsuarioActual _usuarioActual;

    public DeudasController(IDeudaFlujo deudaFlujo, IUsuarioActual usuarioActual)
    {
        _deudaFlujo = deudaFlujo;
        _usuarioActual = usuarioActual;
    }

    /// <summary>Registra una tarjeta, préstamo, mensualidad o suscripción.</summary>
    [HttpPost]
    [ProducesResponseType<DeudaRespuestaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearAsync([FromBody] DeudaSolicitudDto solicitud) =>
        StatusCode(StatusCodes.Status201Created, await _deudaFlujo.CrearAsync(_usuarioActual.ObtenerId(), solicitud));

    /// <summary>
    /// Deudas del usuario con su estado (al día, pendiente o atrasado). Por defecto las activas;
    /// con activas=false, las desactivadas.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DeudaRespuestaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarAsync([FromQuery] bool activas = true) =>
        Ok(await _deudaFlujo.ListarAsync(_usuarioActual.ObtenerId(), activas));

    /// <summary>
    /// Historial de pagos de una deuda (activa o inactiva), del más reciente al más antiguo.
    /// </summary>
    [HttpGet("{id:guid}/pagos")]
    [ProducesResponseType<IReadOnlyList<PagoRespuestaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarPagosAsync([FromRoute] Guid id) =>
        Ok(await _deudaFlujo.ListarPagosAsync(_usuarioActual.ObtenerId(), id));

    /// <summary>Abona a una deuda y devuelve la deuda con el saldo actualizado.</summary>
    [HttpPost("{id:guid}/pagos")]
    [ProducesResponseType<DeudaRespuestaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarPagoAsync([FromRoute] Guid id, [FromBody] PagoSolicitudDto solicitud) =>
        StatusCode(StatusCodes.Status201Created,
            await _deudaFlujo.RegistrarPagoAsync(_usuarioActual.ObtenerId(), id, solicitud));

    /// <summary>
    /// Edita una deuda. Debe enviar la Version que recibió; si la deuda cambió desde entonces,
    /// responde 409 y no guarda.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<DeudaRespuestaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditarAsync([FromRoute] Guid id, [FromBody] DeudaEdicionDto solicitud) =>
        Ok(await _deudaFlujo.EditarAsync(_usuarioActual.ObtenerId(), id, solicitud));

    /// <summary>Pausa la deuda sin borrar su historial. Debe enviar la Version que recibió.</summary>
    [HttpPost("{id:guid}/desactivar")]
    [ProducesResponseType<DeudaRespuestaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DesactivarAsync([FromRoute] Guid id, [FromBody] VersionSolicitudDto solicitud) =>
        Ok(await _deudaFlujo.DesactivarAsync(_usuarioActual.ObtenerId(), id, solicitud));

    /// <summary>
    /// Reactiva la deuda. Una recurrente vencida avanza al próximo vencimiento (hoy o después)
    /// sin cobrar los meses en pausa.
    /// </summary>
    [HttpPost("{id:guid}/reactivar")]
    [ProducesResponseType<DeudaRespuestaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivarAsync([FromRoute] Guid id, [FromBody] VersionSolicitudDto solicitud) =>
        Ok(await _deudaFlujo.ReactivarAsync(_usuarioActual.ObtenerId(), id, solicitud));
}
