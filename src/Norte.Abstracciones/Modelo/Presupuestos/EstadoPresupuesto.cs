namespace Norte.Abstracciones.Modelo.Presupuestos;

/// <summary>
/// Cómo va el gasto de una categoría frente a su límite del mes. No se guarda en la base:
/// lo calcula la entidad <see cref="Presupuesto"/> cada vez con el gasto actual.
/// </summary>
public enum EstadoPresupuesto
{
    Normal = 1,
    CercaDelLimite = 2,
    Excedido = 3
}
