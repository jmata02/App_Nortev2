import { useEffect, useState } from 'react'
import { listarPagos } from '../../api/deudasApi.js'
import { formatearColones } from '../../utilidades/formato.js'
import { formatearFecha } from './fechas.js'

/**
 * Historial de pagos de una deuda, del más reciente al más antiguo. Cada pago dice con texto si fue
 * "Automático" (lo registró la tarea de recurrentes) o "Manual", no solo con color.
 * La página lo monta con key={deuda.version}: cada vez que la deuda cambia (un pago, y también una
 * edición o reactivación) se vuelve a montar y pide la lista otra vez.
 * Props: id (para aria-controls), deudaId.
 */
export default function HistorialPagos({ id, deudaId }) {
  const [pagos, setPagos] = useState(null) // null mientras carga
  const [error, setError] = useState(null)

  useEffect(() => {
    let vigente = true
    listarPagos(deudaId)
      .then((lista) => vigente && setPagos(lista))
      .catch((e) => vigente && setError(e.message))
    return () => {
      vigente = false
    }
  }, [deudaId])

  return (
    <div id={id} className="historial" aria-busy={pagos === null && !error}>
      <p className="historial__titulo">Historial de pagos</p>
      {error ? (
        <p className="mensaje-error" role="alert">
          No se pudo cargar el historial: {error}
        </p>
      ) : (
        // Resumen corto para lectores de pantalla: se anuncia esto, no la lista completa.
        <p className="deudas__vacio" role="status">
          {pagos === null
            ? 'Cargando pagos…'
            : pagos.length === 0
              ? 'Esta deuda todavía no tiene pagos.'
              : `${pagos.length} ${pagos.length === 1 ? 'pago' : 'pagos'}, del más reciente al más antiguo.`}
        </p>
      )}
      {!error && pagos?.length > 0 && (
        <ul className="historial__lista">
          {pagos.map((pago) => (
            <li key={pago.id} className="historial__pago">
              <span>{formatearFecha(pago.fecha)}</span>
              <span className="num">{formatearColones(pago.monto)}</span>
              <span className={`historial__origen ${pago.esAutomatico ? 'historial__origen--automatico' : ''}`}>
                {pago.esAutomatico ? 'Automático' : 'Manual'}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
