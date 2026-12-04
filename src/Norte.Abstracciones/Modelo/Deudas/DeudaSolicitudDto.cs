using System.ComponentModel.DataAnnotations;

namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>Datos para registrar una deuda. [ApiController] responde 400 si no cumplen.</summary>
public record DeudaSolicitudDto(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede pasar de 100 caracteres.")]
    string Nombre,

    [Required(ErrorMessage = "El tipo de deuda es obligatorio.")]
    TipoDeuda? Tipo,

    [Required(ErrorMessage = "El monto total es obligatorio.")]
    decimal? MontoTotal,

    [Required(ErrorMessage = "La fecha de vencimiento es obligatoria.")]
    DateOnly? FechaVencimiento,

    bool EsRecurrente,

    // El Flujo valida que exista en el catálogo y que sea de tipo Gasto.
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    Guid? CategoriaId);
