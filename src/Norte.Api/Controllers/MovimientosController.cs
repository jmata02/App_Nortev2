using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.API;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.Abstracciones.Servicios;

namespace Norte.Api.Controllers;

[ApiController]
[Route("api/movimientos")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class MovimientosController : ControllerBase, IMovimientosController
{
    private readonly ITransaccionFlujo _transaccionFlujo;
    private readonly IUsuarioActual _usuarioActual;

    public MovimientosController(
        ITransaccionFlujo transaccionFlujo,
        IUsuarioActual usuarioActual)
    {
        _transaccionFlujo = transaccionFlujo;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MovimientoRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarAsync(
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] Guid? categoriaId,
        [FromQuery] TipoMovimiento? tipo)
    {
        return Ok(await _transaccionFlujo.ListarAsync(
            _usuarioActual.ObtenerId(),
            desde,
            hasta,
            categoriaId,
            tipo));
    }

    [HttpPost]
    [ProducesResponseType<MovimientoRespuestaDto>(
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearAsync(
        [FromBody] MovimientoSolicitudDto solicitud)
    {
        var movimiento = await _transaccionFlujo.CrearAsync(
            _usuarioActual.ObtenerId(), solicitud);

        return StatusCode(StatusCodes.Status201Created, movimiento);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<MovimientoRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EditarAsync(
        Guid id,
        [FromBody] MovimientoSolicitudDto solicitud)
    {
        return Ok(await _transaccionFlujo.EditarAsync(
            _usuarioActual.ObtenerId(), id, solicitud));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarAsync(Guid id)
    {
        await _transaccionFlujo.EliminarAsync(
            _usuarioActual.ObtenerId(), id);

        return NoContent();
    }
}
