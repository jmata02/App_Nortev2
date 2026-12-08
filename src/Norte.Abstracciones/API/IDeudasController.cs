using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Abstracciones.API;

public interface IDeudasController
{
    Task<IActionResult> CrearAsync(DeudaSolicitudDto solicitud);
    Task<IActionResult> ListarAsync(bool activas);
    Task<IActionResult> ListarPagosAsync(Guid id);
    Task<IActionResult> RegistrarPagoAsync(Guid id, PagoSolicitudDto solicitud);
    Task<IActionResult> EditarAsync(Guid id, DeudaEdicionDto solicitud);
    Task<IActionResult> DesactivarAsync(Guid id, VersionSolicitudDto solicitud);
    Task<IActionResult> ReactivarAsync(Guid id, VersionSolicitudDto solicitud);
}
