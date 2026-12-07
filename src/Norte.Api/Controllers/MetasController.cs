using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.API;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Metas;
using Norte.Abstracciones.Servicios;

namespace Norte.Api.Controllers;

[ApiController]
[Route("api/metas")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class MetasController : ControllerBase, IMetasController
{
    private readonly IMetaAhorroFlujo _metaFlujo;
    private readonly IUsuarioActual _usuarioActual;

    public MetasController(
        IMetaAhorroFlujo metaFlujo,
        IUsuarioActual usuarioActual)
    {
        _metaFlujo = metaFlujo;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MetaRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarAsync()
    {
        return Ok(await _metaFlujo.ListarAsync(
            _usuarioActual.ObtenerId()));
    }

    [HttpPost]
    [ProducesResponseType<MetaRespuestaDto>(
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearAsync(
        [FromBody] MetaSolicitudDto solicitud)
    {
        var meta = await _metaFlujo.CrearAsync(
            _usuarioActual.ObtenerId(), solicitud);

        return StatusCode(StatusCodes.Status201Created, meta);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<MetaRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditarAsync(
        Guid id,
        [FromBody] MetaSolicitudDto solicitud)
    {
        return Ok(await _metaFlujo.EditarAsync(
            _usuarioActual.ObtenerId(), id, solicitud));
    }

    [HttpPost("{id:guid}/aportes")]
    [ProducesResponseType<MetaRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarAporteAsync(
        Guid id,
        [FromBody] AporteSolicitudDto solicitud)
    {
        return Ok(await _metaFlujo.RegistrarAporteAsync(
            _usuarioActual.ObtenerId(), id, solicitud));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EliminarAsync(Guid id)
    {
        await _metaFlujo.EliminarAsync(
            _usuarioActual.ObtenerId(), id);

        return NoContent();
    }
}
