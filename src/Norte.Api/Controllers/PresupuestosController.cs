using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.API;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Presupuestos;
using Norte.Abstracciones.Servicios;

namespace Norte.Api.Controllers;

/// <summary>Límites mensuales por categoría. Todo se filtra por el usuario del token.</summary>
[ApiController]
[Route("api/presupuestos")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class PresupuestosController : ControllerBase, IPresupuestosController
{
    private readonly IPresupuestoFlujo _presupuestoFlujo;
    private readonly IUsuarioActual _usuarioActual;

    public PresupuestosController(IPresupuestoFlujo presupuestoFlujo, IUsuarioActual usuarioActual)
    {
        _presupuestoFlujo = presupuestoFlujo;
        _usuarioActual = usuarioActual;
    }

    /// <summary>Presupuestos del mes con lo gastado y su estado, del más usado al menos usado.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PresupuestoRespuestaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListarAsync([FromQuery] int? anio, [FromQuery] int? mes) =>
        Ok(await _presupuestoFlujo.ListarDelMesAsync(_usuarioActual.ObtenerId(), anio, mes));

    /// <summary>Crea el límite de una categoría en un mes o, si ya existe, lo cambia.</summary>
    [HttpPut]
    [ProducesResponseType<PresupuestoRespuestaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirAsync([FromBody] DefinirPresupuestoSolicitudDto solicitud) =>
        Ok(await _presupuestoFlujo.DefinirAsync(_usuarioActual.ObtenerId(), solicitud));
}
