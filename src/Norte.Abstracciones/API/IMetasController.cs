using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.Modelo.Metas;

namespace Norte.Abstracciones.API;

public interface IMetasController
{
    Task<IActionResult> ListarAsync();

    Task<IActionResult> CrearAsync(
        MetaSolicitudDto solicitud);

    Task<IActionResult> EditarAsync(
        Guid id, MetaSolicitudDto solicitud);

    Task<IActionResult> RegistrarAporteAsync(
        Guid id, AporteSolicitudDto solicitud);

    Task<IActionResult> EliminarAsync(Guid id);
}