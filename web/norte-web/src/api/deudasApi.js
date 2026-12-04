import { solicitar } from './clienteHttp.js'

// Módulo Deudas y pagos recurrentes (Carlos). Todo se filtra en el API por el usuario del token.

/**
 * DeudaRespuestaDto[]: { id, nombre, tipo, montoTotal, montoPendiente, porcentajePagado,
 * fechaVencimiento ('AAAA-MM-DD'), esRecurrente, estado ('AlDia' | 'Pendiente' | 'Atrasado'),
 * categoriaId, categoriaNombre (null = sin categoría), esActiva, version }, ordenadas por
 * vencimiento. El estado y el porcentaje ya vienen calculados. `activas = false` trae las
 * desactivadas.
 */
export const listarDeudas = (activas = true) => solicitar(`/api/deudas?activas=${activas}`)

/** DeudaSolicitudDto: { nombre, tipo, categoriaId, montoTotal, fechaVencimiento, esRecurrente }. */
export const crearDeuda = (deuda) => solicitar('/api/deudas', { metodo: 'POST', cuerpo: deuda })

/**
 * DeudaEdicionDto: los mismos campos que al crear más `version` (la que llegó con la deuda).
 * Si la deuda cambió desde entonces (un pago o el cargo automático), el API responde 409.
 */
export const actualizarDeuda = (deudaId, datos) =>
  solicitar(`/api/deudas/${deudaId}`, { metodo: 'PUT', cuerpo: datos })

/** Pausa la deuda sin borrar su historial. 409 si la versión ya no es la actual. */
export const desactivarDeuda = (deudaId, version) =>
  solicitar(`/api/deudas/${deudaId}/desactivar`, { metodo: 'POST', cuerpo: { version } })

/** Reactiva la deuda; una recurrente vencida pasa al próximo vencimiento sin cobrar la pausa. */
export const reactivarDeuda = (deudaId, version) =>
  solicitar(`/api/deudas/${deudaId}/reactivar`, { metodo: 'POST', cuerpo: { version } })

/**
 * Historial de la deuda (activa o inactiva): PagoRespuestaDto[] { id, monto, fecha ('AAAA-MM-DD'),
 * esAutomatico }, del más reciente al más antiguo. 404 si la deuda no es del usuario.
 */
export const listarPagos = (deudaId) => solicitar(`/api/deudas/${deudaId}/pagos`)

/**
 * PagoSolicitudDto: { monto, fecha? } (sin fecha, el API usa hoy). Devuelve la deuda con el
 * saldo ya actualizado. Si otro pago llegó al mismo tiempo, el API responde 409.
 */
export const registrarPago = (deudaId, pago) =>
  solicitar(`/api/deudas/${deudaId}/pagos`, { metodo: 'POST', cuerpo: pago })
