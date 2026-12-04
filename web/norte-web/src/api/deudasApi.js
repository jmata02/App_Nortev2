import { solicitar } from './clienteHttp.js'

// Módulo Deudas y pagos recurrentes (Carlos). Todo se filtra en el API por el usuario del token.

/**
 * DeudaRespuestaDto[]: { id, nombre, tipo, montoTotal, montoPendiente, porcentajePagado,
 * fechaVencimiento ('AAAA-MM-DD'), esRecurrente, estado ('AlDia' | 'Pendiente' | 'Atrasado') },
 * ordenadas por vencimiento. El estado y el porcentaje ya vienen calculados.
 */
export const listarDeudas = () => solicitar('/api/deudas')

/** DeudaSolicitudDto: { nombre, tipo, montoTotal, fechaVencimiento, esRecurrente }. Devuelve la deuda creada. */
export const crearDeuda = (deuda) => solicitar('/api/deudas', { metodo: 'POST', cuerpo: deuda })

/**
 * PagoSolicitudDto: { monto, fecha? } (sin fecha, el API usa hoy). Devuelve la deuda con el
 * saldo ya actualizado. Si otro pago llegó al mismo tiempo, el API responde 409.
 */
export const registrarPago = (deudaId, pago) =>
  solicitar(`/api/deudas/${deudaId}/pagos`, { metodo: 'POST', cuerpo: pago })
