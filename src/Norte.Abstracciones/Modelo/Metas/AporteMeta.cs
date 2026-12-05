using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Metas;

public class AporteMeta
{
    public Guid Id { get; private set; }
    public Guid MetaAhorroId { get; private set; }
    public decimal Monto { get; private set; }
    public DateOnly Fecha { get; private set; }

    private AporteMeta() { }

    internal static AporteMeta Crear(
        Guid metaAhorroId,
        decimal monto,
        DateOnly fecha)
    {
        if (metaAhorroId == Guid.Empty)
            throw new ReglaNegocioException("La meta es obligatoria.");

        if (monto <= 0m || monto > 9999999999999999.99m ||
            decimal.Round(monto, 2) != monto)
            throw new ReglaNegocioException(
                "El aporte debe ser mayor que cero y tener como máximo dos decimales.");

        if (fecha == default)
            throw new ReglaNegocioException("La fecha del aporte es obligatoria.");

        return new AporteMeta
        {
            Id = Guid.NewGuid(),
            MetaAhorroId = metaAhorroId,
            Monto = monto,
            Fecha = fecha
        };
    }
}