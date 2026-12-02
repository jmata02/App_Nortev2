import { solicitar } from './clienteHttp.js'

// Módulo Presupuestos (Mauricio). Sin año y mes, el API usa el mes actual (UTC).
const consultaPeriodo = (anio, mes) => (anio && mes ? `?anio=${anio}&mes=${mes}` : '')

/**
 * PresupuestoRespuestaDto[]: { id, categoriaId, categoria, anio, mes, montoLimite, gastado,
 * porcentajeUsado, estado }, con estado 'Normal' | 'CercaDelLimite' | 'Excedido'.
 * Vienen ordenados del más usado al menos usado. Gastado, porcentaje y estado los calcula el API.
 */
export const listarPresupuestos = (anio, mes) => solicitar(`/api/presupuestos${consultaPeriodo(anio, mes)}`)

/**
 * Crea el límite de una categoría en un mes o, si ya existe, lo cambia.
 * Cuerpo: { categoriaId, montoLimite, anio?, mes? } (año y mes van juntos o no van).
 * Responde un PresupuestoRespuestaDto. Errores 400, 404 y 409 llegan como Error con mensaje.
 */
export const definirPresupuesto = ({ categoriaId, montoLimite, anio, mes }) =>
  solicitar('/api/presupuestos', {
    metodo: 'PUT',
    cuerpo: anio && mes ? { categoriaId, montoLimite, anio, mes } : { categoriaId, montoLimite },
  })
