using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>
/// Datos nuevos de una deuda. Version es la que la web recibió al cargar la deuda: si ya no
/// coincide (llegó un pago o el cargo automático mientras el formulario estaba abierto), el API
/// responde 409 sin guardar.
/// </summary>
public record DeudaEdicionDto(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede pasar de 100 caracteres.")]
    string Nombre,

    [Required(ErrorMessage = "El tipo de deuda es obligatorio.")]
    TipoDeuda? Tipo,

    [Required(ErrorMessage = "La categoría es obligatoria.")]
    Guid? CategoriaId,

    [Required(ErrorMessage = "El monto total es obligatorio.")]
    decimal? MontoTotal,

    [Required(ErrorMessage = "La fecha de vencimiento es obligatoria.")]
    DateOnly? FechaVencimiento,

    bool EsRecurrente,

    [Required(ErrorMessage = "Falta la versión de la deuda; recargue la página.")]
    uint? Version);
