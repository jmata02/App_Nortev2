import {
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  filter,
  from,
  map,
  merge,
  of,
  scan,
  shareReplay,
  startWith,
  switchMap,
} from 'rxjs'
import { listarPresupuestos } from '../api/presupuestosApi.js'

/**
 * Flujo de cambios financieros compartido por los módulos (responsable: Mauricio).
 * Paradigma reactivo.
 *
 * Eventos vs. reactivo:
 * - El EVENTO del usuario INICIA la acción: onSubmit → llamada al API → publicarCambio(...).
 * - El FLUJO REACTIVO PROPAGA las consecuencias: todo módulo suscrito (Presupuestos, Dashboard,
 *   Metas) se entera y se actualiza solo. Quien publica no sabe quién escucha.
 *
 * Todos los flujos se crean una sola vez, aquí, a nivel de módulo (nunca dentro de un render).
 */

/** Tipos de cambio que los módulos pueden publicar. */
export const TIPOS_CAMBIO = Object.freeze({
  GASTO: 'Gasto',
  INGRESO: 'Ingreso',
  PRESUPUESTO: 'Presupuesto',
  META: 'Meta',
  DEUDA: 'Deuda',
})

/** Qué le pasó al dato. Usar estas constantes en lugar de escribir el texto a mano. */
export const ACCIONES_CAMBIO = Object.freeze({
  CREADO: 'creado',
  EDITADO: 'editado',
  ELIMINADO: 'eliminado',
  DEFINIDO: 'definido',
  // Deudas: se registró un pago, o la deuda se desactivó o se reactivó.
  PAGADO: 'pagado',
  DESACTIVADO: 'desactivado',
  REACTIVADO: 'reactivado',
})

/** Estados que manda el API en PresupuestoRespuestaDto.estado. */
export const ESTADOS_PRESUPUESTO = Object.freeze({
  NORMAL: 'Normal',
  CERCA_DEL_LIMITE: 'CercaDelLimite',
  EXCEDIDO: 'Excedido',
})

// Reactivo: la fuente. Es privada para que nadie emita sin pasar por publicarCambio.
const cambios$ = new Subject()

/**
 * Avisa a los suscritos que algo cambió. Se llama DESPUÉS de que el API confirmó el cambio.
 * No lleva montos: la web no calcula dinero; quien escucha vuelve a pedir los números al API.
 *
 * @param {{
 *   tipo: 'Gasto'|'Ingreso'|'Presupuesto'|'Meta'|'Deuda',
 *   accion: 'creado'|'editado'|'eliminado'|'definido'|'pagado'|'desactivado'|'reactivado',
 *   categoriaId?: string,
 *   deudaId?: string,
 *   fecha?: string
 * }} cambio Usar TIPOS_CAMBIO y ACCIONES_CAMBIO. Ejemplo desde Movimientos:
 *   publicarCambio({ tipo: TIPOS_CAMBIO.GASTO, accion: ACCIONES_CAMBIO.CREADO, categoriaId, fecha })
 */
export const publicarCambio = (cambio) => cambios$.next(cambio)

// Reactivo: vista de solo lectura de la fuente; los módulos se suscriben a esto.
export const cambiosFinancieros$ = cambios$.asObservable()

// Reactivo (filter): solo dejan pasar los cambios que mueven lo gastado contra un límite.
export const cambiosQueAfectanPresupuestos$ = cambiosFinancieros$.pipe(
  filter((cambio) => cambio.tipo === TIPOS_CAMBIO.GASTO || cambio.tipo === TIPOS_CAMBIO.PRESUPUESTO),
)

// Reactivo (scan): acumula los últimos 10 cambios recibidos, del más nuevo al más viejo.
// Es estado acumulado sin dinero; sirve para ver en pantalla que la propagación ocurre.
// Con refCount y startWith, un suscriptor nuevo ve [] si no había nadie más suscrito.
export const historialCambios$ = cambiosFinancieros$.pipe(
  scan((historial, cambio) => [{ ...cambio, recibidoEn: new Date() }, ...historial].slice(0, 10), []),
  startWith([]),
  shareReplay({ bufferSize: 1, refCount: true }),
)

// Pedido explícito de "traer de nuevo" (por ejemplo, al cambiar de página). Sin esto, como el
// menú siempre está suscrito, la lista guardada por shareReplay podría quedar vieja si el dato
// cambió fuera de esta pestaña (otro dispositivo, o el mes cambió en UTC).
const recargas$ = new Subject()
export const recargarPresupuestos = () => recargas$.next()

// Reactivo: los presupuestos del mes se recargan solos cada vez que llega un cambio relevante.
export const presupuestosDelMes$ = merge(
  // debounceTime: una ráfaga de cambios (por ejemplo, 3 gastos seguidos) produce una sola recarga.
  cambiosQueAfectanPresupuestos$.pipe(debounceTime(300)),
  // merge: también recarga cuando alguien lo pide con recargarPresupuestos().
  recargas$,
).pipe(
  // startWith: emite al suscribirse, para hacer la carga inicial sin esperar un cambio.
  startWith(null),
  // switchMap: pide la lista al API; si llega otro cambio antes de que responda, descarta la vieja.
  switchMap(() =>
    from(listarPresupuestos()).pipe(
      map((presupuestos) => ({ presupuestos, error: null, cargando: false })),
      // catchError va DENTRO del switchMap: un error del API no mata el flujo, solo esta carga.
      catchError((error) => of({ presupuestos: [], error: error.message, cargando: false })),
    ),
  ),
  // shareReplay: todos los suscriptores comparten una sola petición y reciben el último valor.
  // refCount: true suelta la caché cuando nadie escucha (al cerrar sesión no queda la del otro usuario).
  shareReplay({ bufferSize: 1, refCount: true }),
)

// Reactivo (map): de la lista del API se derivan las alertas; el estado lo decidió el backend.
export const alertasPresupuesto$ = presupuestosDelMes$.pipe(
  map(({ presupuestos }) => presupuestos.filter((presupuesto) => presupuesto.estado !== ESTADOS_PRESUPUESTO.NORMAL)),
)

// Reactivo (map + distinctUntilChanged): cuántas alertas hay; solo emite cuando el número cambia.
export const cantidadAlertas$ = alertasPresupuesto$.pipe(
  map((alertas) => alertas.length),
  distinctUntilChanged(),
)

// Solo en desarrollo: permite probar la propagación desde la consola del navegador, sin
// Movimientos. Ejemplo: __norte.publicarCambio({ tipo: __norte.TIPOS_CAMBIO.GASTO, accion: 'creado', categoriaId: '...' })
// Vite reemplaza import.meta.env.DEV por false en el build y elimina este bloque.
if (import.meta.env.DEV) {
  window.__norte = Object.freeze({ publicarCambio, TIPOS_CAMBIO, ACCIONES_CAMBIO })
}
