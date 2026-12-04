using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Deudas;
using Norte.Abstracciones.Reglas;

namespace Norte.Flujo;

/// <summary>
/// Casos de uso de deudas: valida, deja que la entidad aplique sus reglas, guarda con el DA y
/// devuelve DTOs con el estado calculado para la fecha de hoy.
/// </summary>
public class DeudaFlujo : IDeudaFlujo
{
    private readonly IDeudaDA _deudaDA;
    private readonly ICategoriaDA _categoriaDA;
    private readonly IReglaMontoPositivo _reglaMonto;
    private readonly TimeProvider _reloj;

    public DeudaFlujo(IDeudaDA deudaDA, ICategoriaDA categoriaDA, IReglaMontoPositivo reglaMonto, TimeProvider reloj)
    {
        _deudaDA = deudaDA;
        _categoriaDA = categoriaDA;
        _reglaMonto = reglaMonto;
        _reloj = reloj;
    }

    public async Task<DeudaRespuestaDto> CrearAsync(Guid usuarioId, DeudaSolicitudDto solicitud)
    {
        var montoTotal = solicitud.MontoTotal ?? 0m;
        ValidarMonto(montoTotal, "El monto total");

        // Una recurrente con vencimiento pasado haría que la tarea en segundo plano generara un
        // pago automático por cada mes atrasado. Vencer hoy sí se permite.
        var hoy = Hoy();
        var fechaVencimiento = solicitud.FechaVencimiento ?? default;
        if (solicitud.EsRecurrente && fechaVencimiento < hoy)
            throw new ReglaNegocioException(
                "Una deuda recurrente no puede registrarse ya vencida: indique el próximo vencimiento.");

        var categoria = await ObtenerCategoriaDeGastoAsync(solicitud.CategoriaId);

        var deuda = Deuda.Crear(usuarioId, solicitud.Nombre, solicitud.Tipo ?? default,
            montoTotal, fechaVencimiento, solicitud.EsRecurrente, categoria.Id);
        await _deudaDA.AgregarAsync(deuda);
        return ADto(deuda, hoy, categoria.Nombre);
    }

    public async Task<IReadOnlyList<DeudaRespuestaDto>> ListarAsync(Guid usuarioId, bool activas)
    {
        var hoy = Hoy();
        var deudas = await _deudaDA.ListarAsync(usuarioId, activas);
        // Un solo viaje al catálogo para poner el nombre de la categoría a todas las deudas.
        var categorias = (await _categoriaDA.ListarAsync(null)).ToDictionary(c => c.Id, c => c.Nombre);
        return deudas
            .Select(d => ADto(d, hoy, d.CategoriaId is Guid id ? categorias.GetValueOrDefault(id) : null))
            .ToList();
    }

    public async Task<IReadOnlyList<PagoRespuestaDto>> ListarPagosAsync(Guid usuarioId, Guid deudaId)
    {
        var pagos = await _deudaDA.ListarPagosAsync(usuarioId, deudaId)
            ?? throw new RecursoNoEncontradoException("la deuda", deudaId);
        return pagos.Select(p => new PagoRespuestaDto(p.Id, p.Monto, p.Fecha, p.EsAutomatico)).ToList();
    }

    public async Task<DeudaRespuestaDto> RegistrarPagoAsync(Guid usuarioId, Guid deudaId, PagoSolicitudDto solicitud)
    {
        var monto = solicitud.Monto ?? 0m;
        ValidarMonto(monto, "El monto del pago");

        var hoy = Hoy();
        var fecha = solicitud.Fecha ?? hoy;
        if (fecha > hoy)
            throw new ReglaNegocioException("La fecha del pago no puede ser futura.");

        var deuda = await _deudaDA.ObtenerParaModificarAsync(usuarioId, deudaId)
            ?? throw new RecursoNoEncontradoException("la deuda", deudaId);

        // La entidad descuenta el saldo y crea el pago; el DA guarda ambos en una transacción.
        var pago = deuda.RegistrarPago(monto, fecha);
        await _deudaDA.GuardarPagoAsync(pago);
        return ADto(deuda, hoy, await NombreCategoriaAsync(deuda.CategoriaId));
    }

    public async Task<DeudaRespuestaDto> EditarAsync(Guid usuarioId, Guid deudaId, DeudaEdicionDto solicitud)
    {
        var montoTotal = solicitud.MontoTotal ?? 0m;
        ValidarMonto(montoTotal, "El monto total");

        // Primero que la deuda exista y sea del usuario (404), después el resto de los datos.
        var deuda = await _deudaDA.ObtenerParaModificarAsync(usuarioId, deudaId)
            ?? throw new RecursoNoEncontradoException("la deuda", deudaId);
        ValidarVersion(deuda, solicitud.Version);
        var categoria = await ObtenerCategoriaDeGastoAsync(solicitud.CategoriaId);

        var hoy = Hoy();
        deuda.Editar(solicitud.Nombre, solicitud.Tipo ?? default, categoria.Id, montoTotal,
            solicitud.FechaVencimiento ?? default, solicitud.EsRecurrente, hoy);
        await _deudaDA.GuardarCambiosAsync(deuda);
        return ADto(deuda, hoy, categoria.Nombre);
    }

    public Task<DeudaRespuestaDto> DesactivarAsync(Guid usuarioId, Guid deudaId, VersionSolicitudDto solicitud) =>
        CambiarActivacionAsync(usuarioId, deudaId, solicitud.Version, (deuda, _) => deuda.Desactivar());

    public Task<DeudaRespuestaDto> ReactivarAsync(Guid usuarioId, Guid deudaId, VersionSolicitudDto solicitud) =>
        CambiarActivacionAsync(usuarioId, deudaId, solicitud.Version, (deuda, hoy) => deuda.Reactivar(hoy));

    // Desactivar y reactivar siguen los mismos pasos; solo cambia el método de la entidad.
    private async Task<DeudaRespuestaDto> CambiarActivacionAsync(Guid usuarioId, Guid deudaId, uint? version,
        Action<Deuda, DateOnly> cambio)
    {
        var deuda = await _deudaDA.ObtenerParaModificarAsync(usuarioId, deudaId)
            ?? throw new RecursoNoEncontradoException("la deuda", deudaId);
        ValidarVersion(deuda, version);

        var hoy = Hoy();
        cambio(deuda, hoy);
        await _deudaDA.GuardarCambiosAsync(deuda);
        return ADto(deuda, hoy, await NombreCategoriaAsync(deuda.CategoriaId));
    }

    // Concurrencia optimista, primera capa: la versión que la web vio al abrir el formulario debe
    // ser la actual. La segunda capa es el xmin en el DA, para lo que llegue entre leer y guardar.
    private static void ValidarVersion(Deuda deuda, uint? versionVista)
    {
        if (versionVista != deuda.Version)
            throw new ConflictoException(
                "La deuda cambió mientras tenía el formulario abierto (llegó un pago o el cargo " +
                "automático). Su cambio no se guardó: revise los datos actuales e intente de nuevo.");
    }

    // Las deudas solo usan categorías de gasto del catálogo existente (no se crean nuevas).
    private async Task<Categoria> ObtenerCategoriaDeGastoAsync(Guid? categoriaId)
    {
        if (categoriaId is not Guid id || id == Guid.Empty)
            throw new ReglaNegocioException("La categoría es obligatoria.");
        var categoria = await _categoriaDA.ObtenerPorIdAsync(id);
        if (categoria is null || categoria.Tipo != TipoMovimiento.Gasto)
            throw new ReglaNegocioException("La categoría no existe o no es una categoría de gasto.");
        return categoria;
    }

    private async Task<string?> NombreCategoriaAsync(Guid? categoriaId) =>
        categoriaId is Guid id ? (await _categoriaDA.ObtenerPorIdAsync(id))?.Nombre : null;

    private void ValidarMonto(decimal monto, string queMonto)
    {
        if (!_reglaMonto.EsValido(monto))
            throw new ReglaNegocioException($"{queMonto} debe ser mayor que cero y tener como máximo dos decimales.");
    }

    private DateOnly Hoy() => DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime);

    private static DeudaRespuestaDto ADto(Deuda deuda, DateOnly hoy, string? categoriaNombre) =>
        new(deuda.Id, deuda.Nombre, deuda.Tipo, deuda.MontoTotal, deuda.MontoPendiente,
            deuda.PorcentajePagado(), deuda.FechaVencimiento, deuda.EsRecurrente, deuda.CalcularEstado(hoy),
            deuda.CategoriaId, categoriaNombre, deuda.EsActiva, deuda.Version);
}
