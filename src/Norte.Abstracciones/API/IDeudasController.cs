using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.Modelo.Deudas;

namespace Norte.Abstracciones.API;

public interface IDeudasController
{
    Task<IActionResult> CrearAsync(DeudaSolicitudDto solicitud);
    Task<IActionResult> ListarAsync();
    Task<IActionResult> RegistrarPagoAsync(Guid id, PagoSolicitudDto solicitud);
    Task<IActionResult> EditarAsync(Guid id, DeudaEdicionDto solicitud);
}
