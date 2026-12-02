using Microsoft.AspNetCore.Mvc;
using Norte.Abstracciones.Modelo.Presupuestos;

namespace Norte.Abstracciones.API;

public interface IPresupuestosController
{
    Task<IActionResult> ListarAsync(int? anio, int? mes);
    Task<IActionResult> DefinirAsync(DefinirPresupuestoSolicitudDto solicitud);
}
