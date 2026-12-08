using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Abstracciones.Modelo.Deudas;

/// <summary>
/// Tarjeta, préstamo, mensualidad o suscripción. Módulo Deudas y pagos recurrentes.
/// Responsable: Carlos.
///
/// Paradigma orientado a objetos: los setters son privados; una deuda solo nace con
/// <see cref="Crear"/> y su saldo solo cambia con <see cref="RegistrarPago"/>, <see cref="Editar"/> y, en las
/// recurrentes, con <see cref="RenovarHasta"/>, que protegen sus reglas (encapsulamiento). Así no puede existir una deuda con saldo negativo ni un pago
/// que no quede en el historial.
/// </summary>
public class Deuda
{
    /// <summary>Días antes del vencimiento en que una deuda con saldo pasa a "Pendiente".</summary>
    public const int DiasDeAviso = 7;

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public TipoDeuda Tipo { get; private set; }

    /// <summary>Dinero siempre en decimal, nunca double/float (riesgo 3).</summary>
    public decimal MontoTotal { get; private set; }
    public decimal MontoPendiente { get; private set; }

    /// <summary>Fecha sin hora (riesgo 4).</summary>
    public DateOnly FechaVencimiento { get; private set; }
    public bool EsRecurrente { get; private set; }

    /// <summary>
    /// Categoría de gasto del catálogo compartido. Los pagos no la copian: se sabe por su deuda
    /// (PagoDeuda.DeudaId). Hoy solo clasifica la deuda en la web. Es null solo en deudas
    /// registradas antes de que existiera (se muestran como "Sin categoría" hasta editarlas).
    /// </summary>
    public Guid? CategoriaId { get; private set; }

    /// <summary>
    /// Una deuda inactiva no se borra: conserva su historial, pero no admite pagos ni edición y
    /// la tarea de pagos recurrentes no la renueva. Cambia solo con Desactivar y Reactivar.
    /// </summary>
    public bool EsActiva { get; private set; }

    /// <summary>Token de concurrencia optimista (columna xmin de PostgreSQL, riesgo 6).</summary>
    public uint Version { get; private set; }

    // La lista solo se modifica desde RegistrarPago; afuera se ve de solo lectura.
    private readonly List<PagoDeuda> _pagos = new();
    public IReadOnlyCollection<PagoDeuda> Pagos => _pagos;

    // EF Core usa este constructor para leer deudas de la base.
    private Deuda() { }

    /// <summary>Fábrica: crea una deuda nueva validando sus datos. El saldo empieza igual al total.</summary>
    public static Deuda Crear(Guid usuarioId, string nombre, TipoDeuda tipo, decimal montoTotal,
        DateOnly fechaVencimiento, bool esRecurrente, Guid categoriaId)
    {
        if (usuarioId == Guid.Empty)
            throw new ReglaNegocioException("La deuda debe pertenecer a un usuario.");
        ValidarDatos(nombre, tipo, categoriaId, montoTotal);

        return new Deuda
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nombre = nombre.Trim(),
            Tipo = tipo,
            MontoTotal = montoTotal,
            MontoPendiente = montoTotal,
            FechaVencimiento = fechaVencimiento,
            EsRecurrente = esRecurrente,
            CategoriaId = categoriaId,
            EsActiva = true
        };
    }

    /// <summary>
    /// Cambia los datos de la deuda protegiendo lo ya pagado: el historial de pagos no se toca y
    /// el saldo se recalcula como total nuevo menos lo pagado en el período actual.
    /// </summary>
    public void Editar(string nombre, TipoDeuda tipo, Guid categoriaId, decimal montoTotal,
        DateOnly fechaVencimiento, bool esRecurrente, DateOnly hoy)
    {
        ValidarQueEsteActiva("editarla");
        ValidarDatos(nombre, tipo, categoriaId, montoTotal);

        // Si la tarea en segundo plano todavía no cobró un vencimiento ya pasado, editar ahora
        // movería la fecha y se perderían esos cargos en silencio: primero que corra la tarea.
        if (EsRecurrente && FechaVencimiento < hoy)
            throw new ReglaNegocioException(
                "Esta deuda recurrente tiene un cargo automático pendiente de registrar. " +
                "Intente editarla de nuevo en un rato (la tarea corre cada hora).");

        // Igual que al crear: una recurrente vencida generaría cargos automáticos atrasados.
        if (esRecurrente && fechaVencimiento < hoy)
            throw new ReglaNegocioException(
                "Una deuda recurrente no puede quedar con el vencimiento pasado: indique el próximo vencimiento.");

        var pagado = MontoTotal - MontoPendiente;
        if (montoTotal < pagado)
            throw new ReglaNegocioException(
                $"El monto total ({montoTotal:0.00}) no puede ser menor que lo ya pagado en este período ({pagado:0.00}).");

        Nombre = nombre.Trim();
        Tipo = tipo;
        CategoriaId = categoriaId;
        MontoTotal = montoTotal;
        MontoPendiente = montoTotal - pagado;
        FechaVencimiento = fechaVencimiento;
        EsRecurrente = esRecurrente;
    }

    /// <summary>
    /// Abona a la deuda: descuenta el saldo y deja el pago en el historial, en una sola
    /// operación para que nunca queden desalineados.
    /// </summary>
    public PagoDeuda RegistrarPago(decimal monto, DateOnly fecha, bool esAutomatico = false)
    {
        ValidarQueEsteActiva("registrar pagos");
        ValidarMonto(monto, "El monto del pago");
        if (MontoPendiente == 0)
            throw new ReglaNegocioException("La deuda ya está pagada.");
        if (monto > MontoPendiente)
            throw new ReglaNegocioException(
                $"El pago ({monto:0.00}) supera el saldo pendiente ({MontoPendiente:0.00}).");

        var pago = PagoDeuda.Crear(Id, monto, fecha, esAutomatico);
        _pagos.Add(pago);
        MontoPendiente -= monto;
        return pago;
    }

    /// <summary>
    /// Estado según el saldo y los días que faltan para el vencimiento:
    /// sin saldo → AlDia; vencida con saldo → Atrasado; vence en <see cref="DiasDeAviso"/>
    /// días o menos → Pendiente; más lejos → AlDia.
    /// Recibe "hoy" en vez de leer el reloj, así el resultado se puede probar con cualquier fecha.
    /// </summary>
    public EstadoPago CalcularEstado(DateOnly hoy)
    {
        if (MontoPendiente == 0)
            return EstadoPago.AlDia;
        if (hoy > FechaVencimiento)
            return EstadoPago.Atrasado;

        var diasParaVencer = FechaVencimiento.DayNumber - hoy.DayNumber;
        return diasParaVencer <= DiasDeAviso ? EstadoPago.Pendiente : EstadoPago.AlDia;
    }

    /// <summary>
    /// Para deudas recurrentes (suscripciones, mensualidades): por cada vencimiento que ya llegó
    /// (incluido hoy), registra un pago automático por el saldo que quede, como un cargo
    /// domiciliado, y abre el período siguiente: vencimiento un mes después y saldo igual al total.
    /// Si la tarea estuvo detenida varios meses, genera un pago por cada período atrasado.
    /// </summary>
    public IReadOnlyList<PagoDeuda> RenovarHasta(DateOnly hoy)
    {
        if (!EsRecurrente)
            throw new ReglaNegocioException("Solo una deuda recurrente se renueva.");

        var generados = new List<PagoDeuda>();
        // Una deuda en pausa no genera cargos (el DA tampoco la lista; esto es la segunda barrera).
        if (!EsActiva)
            return generados;

        while (FechaVencimiento <= hoy)
        {
            // Si el usuario ya pagó el período a mano, no se genera un pago doble.
            if (MontoPendiente > 0)
                generados.Add(RegistrarPago(MontoPendiente, FechaVencimiento, esAutomatico: true));

            // AddMonths ajusta al último día del mes: un 31 de enero pasa a 28 de febrero.
            FechaVencimiento = FechaVencimiento.AddMonths(1);
            MontoPendiente = MontoTotal;
        }
        return generados;
    }

    /// <summary>Pausa la deuda sin borrar nada: deja de admitir pagos, edición y cargos automáticos.</summary>
    public void Desactivar()
    {
        if (!EsActiva)
            throw new ReglaNegocioException("La deuda ya está desactivada.");
        EsActiva = false;
    }

    /// <summary>
    /// Vuelve a activar la deuda. Una no recurrente queda tal como estaba. Una recurrente con el
    /// vencimiento pasado NO cobra los meses en pausa: el vencimiento avanza mes a mes hasta hoy
    /// o después y, si avanzó, el período nuevo empieza con el saldo igual al total. Si el nuevo
    /// vencimiento es hoy, la tarea en segundo plano registra el cargo en su próximo ciclo.
    /// </summary>
    public void Reactivar(DateOnly hoy)
    {
        if (EsActiva)
            throw new ReglaNegocioException("La deuda ya está activa.");
        EsActiva = true;

        if (!EsRecurrente || FechaVencimiento >= hoy)
            return;

        // A diferencia de RenovarHasta, aquí no se llama a RegistrarPago: no hay cargos en pausa.
        while (FechaVencimiento < hoy)
            FechaVencimiento = FechaVencimiento.AddMonths(1);
        MontoPendiente = MontoTotal;
    }

    /// <summary>Qué parte del total ya se pagó, de 0 a 100, con dos decimales.</summary>
    public decimal PorcentajePagado() =>
        decimal.Round((MontoTotal - MontoPendiente) / MontoTotal * 100m, 2, MidpointRounding.AwayFromZero);

    private void ValidarQueEsteActiva(string paraQue)
    {
        if (!EsActiva)
            throw new ReglaNegocioException($"La deuda está desactivada: reactívela para {paraQue}.");
    }

    // Reglas comunes a Crear y Editar.
    private static void ValidarDatos(string nombre, TipoDeuda tipo, Guid categoriaId, decimal montoTotal)
    {
        if (categoriaId == Guid.Empty)
            throw new ReglaNegocioException("La categoría de la deuda es obligatoria.");
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre de la deuda es obligatorio.");
        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("El tipo de deuda no es válido.");
        ValidarMonto(montoTotal, "El monto total");
    }

    // La columna es numeric(18,2): se rechaza un monto con más de dos decimales en vez de
    // redondearlo a escondidas (riesgo 3). Repite la idea de IReglaMontoPositivo porque una
    // entidad no recibe dependencias inyectadas; el Flujo también valida con esa regla.
    private static void ValidarMonto(decimal monto, string queMonto)
    {
        if (monto <= 0)
            throw new ReglaNegocioException($"{queMonto} debe ser mayor que cero.");
        if (decimal.Round(monto, 2) != monto)
            throw new ReglaNegocioException($"{queMonto} no puede tener más de dos decimales.");
    }
}
