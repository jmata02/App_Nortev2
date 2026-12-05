using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;

namespace Norte.Abstracciones.API;

public interface IMovimientosController
{
    Task<IActionResult> ListarAsync(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? categoriaId,
        TipoMovimiento? tipo);

    Task<IActionResult> CrearAsync(
        MovimientoSolicitudDto solicitud);

    Task<IActionResult> EditarAsync(
        Guid id,
        MovimientoSolicitudDto solicitud);

    Task<IActionResult> EliminarAsync(Guid id);
}