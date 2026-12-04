using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>
/// Para desactivar o reactivar: la Version que la web recibió. Si la deuda cambió desde
/// entonces, el API responde 409 sin aplicar el cambio.
/// </summary>
public record VersionSolicitudDto(
    [Required(ErrorMessage = "Falta la versión de la deuda; recargue la página.")]
    uint? Version);
