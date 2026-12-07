using Norte.Abstracciones.DA;
using Norte.Abstracciones.Flujo;
using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;
using Norte.Abstracciones.Modelo.Movimientos;
using Norte.Abstracciones.Reglas;

namespace Norte.Flujo;

public class TransaccionFlujo : ITransaccionFlujo
{
    private readonly ITransaccionDA _transaccionDA;
    private readonly ICategoriaDA _categoriaDA;
    private readonly IReglaMontoPositivo _reglaMontoPositivo;
    private readonly TimeProvider _reloj;

    public TransaccionFlujo(
        ITransaccionDA transaccionDA,
        ICategoriaDA categoriaDA,
        IReglaMontoPositivo reglaMontoPositivo,
        TimeProvider reloj)
    {
        _transaccionDA = transaccionDA;
        _categoriaDA = categoriaDA;
        _reglaMontoPositivo = reglaMontoPositivo;
        _reloj = reloj;
    }

    public async Task<IReadOnlyList<MovimientoRespuestaDto>> ListarAsync(
        Guid usuarioId,
        DateOnly? desde,
        DateOnly? hasta,
        Guid? categoriaId,
        TipoMovimiento? tipo)
    {
        if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
            throw new ReglaNegocioException(
                "La fecha inicial no puede ser mayor que la fecha final.");

        if (tipo.HasValue && !Enum.IsDefined(tipo.Value))
            throw new ReglaNegocioException("El tipo de movimiento no es válido.");

        var transacciones = await _transaccionDA.ListarAsync(
            usuarioId, desde, hasta, categoriaId, tipo);

        var categorias = await _categoriaDA.ListarAsync(null);

        var nombres = categorias.ToDictionary(c => c.Id, c => c.Nombre);

        return transacciones
            .Select(t => ADto(
                t,
                nombres.GetValueOrDefault(t.CategoriaId, "Sin categoría")))
            .ToList();
    }

    public async Task<MovimientoRespuestaDto> CrearAsync(
        Guid usuarioId,
        MovimientoSolicitudDto solicitud)
    {
        var datos = await ValidarSolicitudAsync(solicitud);

        var transaccion = Transaccion.Crear(
            usuarioId,
            datos.Categoria.Id,
            datos.Tipo,
            datos.Monto,
            datos.Fecha,
            solicitud.Descripcion,
            _reloj.GetUtcNow().UtcDateTime);

        await _transaccionDA.AgregarAsync(transaccion);

        return ADto(transaccion, datos.Categoria.Nombre);
    }

    public async Task<MovimientoRespuestaDto> EditarAsync(
        Guid usuarioId,
        Guid id,
        MovimientoSolicitudDto solicitud)
    {
        var transaccion = await _transaccionDA
            .ObtenerParaEditarAsync(usuarioId, id)
            ?? throw new RecursoNoEncontradoException("el movimiento", id);

        var datos = await ValidarSolicitudAsync(solicitud);

        transaccion.Editar(
            datos.Categoria.Id,
            datos.Tipo,
            datos.Monto,
            datos.Fecha,
            solicitud.Descripcion);

        await _transaccionDA.GuardarCambiosAsync();

        return ADto(transaccion, datos.Categoria.Nombre);
    }

    public async Task EliminarAsync(Guid usuarioId, Guid id)
    {
        var transaccion = await _transaccionDA
            .ObtenerParaEditarAsync(usuarioId, id)
            ?? throw new RecursoNoEncontradoException("el movimiento", id);

        await _transaccionDA.EliminarAsync(transaccion);
    }

    private async Task<(Categoria Categoria, TipoMovimiento Tipo,
        decimal Monto, DateOnly Fecha)> ValidarSolicitudAsync(
        MovimientoSolicitudDto solicitud)
    {
        var categoriaId = solicitud.CategoriaId
            ?? throw new ReglaNegocioException("La categoría es obligatoria.");

        var tipo = solicitud.Tipo
            ?? throw new ReglaNegocioException("El tipo de movimiento es obligatorio.");

        var monto = solicitud.Monto
            ?? throw new ReglaNegocioException("El monto es obligatorio.");

        var fecha = solicitud.Fecha
            ?? throw new ReglaNegocioException("La fecha es obligatoria.");

        if (!_reglaMontoPositivo.EsValido(monto))
            throw new ReglaNegocioException(
                "El monto debe ser mayor que cero y tener como máximo dos decimales.");

        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("El tipo de movimiento no es válido.");

        var categoria = await _categoriaDA.ObtenerPorIdAsync(categoriaId)
            ?? throw new RecursoNoEncontradoException("la categoría", categoriaId);

        if (categoria.Tipo != tipo)
            throw new ReglaNegocioException(
                "La categoría no corresponde al tipo de movimiento.");

        return (categoria, tipo, monto, fecha);
    }

    private static MovimientoRespuestaDto ADto(
        Transaccion transaccion, string categoria)
    {
        return new MovimientoRespuestaDto(
            transaccion.Id,
            transaccion.CategoriaId,
            categoria,
            transaccion.Tipo,
            transaccion.Monto,
            transaccion.Fecha,
            transaccion.Descripcion);
    }
}
