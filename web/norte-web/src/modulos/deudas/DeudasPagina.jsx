import { useEffect, useState } from 'react'
import { listarDeudas } from '../../api/deudasApi.js'
import { BarraProgreso, Chip } from '../../componentes/Indicadores.jsx'
import Panel from '../../componentes/Panel.jsx'
import { publicarCambio } from '../../reactivo/almacenFinanciero.js'
import { formatearColones } from '../../utilidades/formato.js'
import { formatearFecha } from './fechas.js'
import FormularioDeuda from './FormularioDeuda.jsx'
import FormularioPago from './FormularioPago.jsx'
import { nombreTipo } from './tiposDeuda.js'
import './Deudas.css'

// Cómo se ve cada estado de la propuesta: al día, pendiente o atrasado.
const PRESENTACION_ESTADO = {
  AlDia: { texto: 'Al día', estilo: 'ok' },
  Pendiente: { texto: 'Pendiente', estilo: 'pendiente' },
  Atrasado: { texto: 'Atrasado', estilo: 'alerta' },
}

/**
 * Deudas y pagos recurrentes (Carlos). La página solo presenta lo que manda el API: el estado,
 * el porcentaje pagado y el saldo después de un pago los calcula el backend.
 */
export default function DeudasPagina() {
  const [deudas, setDeudas] = useState([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState(null)
  const [version, setVersion] = useState(0)
  const [creando, setCreando] = useState(false)
  const [deudaEnPago, setDeudaEnPago] = useState(null)

  // Carga (y recarga cuando cambia `version`).
  useEffect(() => {
    let vigente = true
    listarDeudas()
      .then((datos) => {
        if (!vigente) return
        setDeudas(datos)
        setError(null)
      })
      .catch((e) => vigente && setError(e.message))
      .finally(() => vigente && setCargando(false))
    return () => {
      vigente = false
    }
  }, [version])

  const recargar = () => setVersion((anterior) => anterior + 1)

  // Paradigma orientado a eventos: el clic abre el formulario de una deuda (o lo cierra).
  const manejarClicPagar = (deudaId) => setDeudaEnPago((actual) => (actual === deudaId ? null : deudaId))

  // Después del pago se reemplaza la tarjeta con la deuda que devolvió el servidor y se pide la
  // lista de nuevo (así una recarga anterior, más lenta, no pisa el saldo nuevo).
  // Luego se publica el cambio en el flujo reactivo: le llega a quien esté suscrito en ese
  // momento (hoy, el Dashboard cuando está en pantalla), sin que esta página sepa quién escucha.
  const manejarPagoRegistrado = (deudaActualizada) => {
    setDeudas((actuales) => actuales.map((d) => (d.id === deudaActualizada.id ? deudaActualizada : d)))
    setDeudaEnPago(null)
    recargar()
    publicarCambio({ tipo: 'pago-deuda', deudaId: deudaActualizada.id })
  }

  // Si el pago falla, se recarga la lista siempre (clienteHttp no expone el código HTTP): así un
  // 409 porque otro pago llegó primero muestra el saldo real. El formulario sigue abierto con el
  // mensaje del API.
  const manejarPagoFallido = () => recargar()

  const manejarDeudaCreada = () => {
    setCreando(false)
    recargar()
    publicarCambio({ tipo: 'deuda-creada' })
  }

  return (
    <section>
      <div className="cabecera">
        <div>
          <h1>Deudas y pagos recurrentes</h1>
          <p>Tarjetas, préstamos y mensualidades.</p>
        </div>
        <button className="accion" type="button" onClick={() => setCreando(true)} disabled={creando}>
          + Agregar deuda
        </button>
      </div>

      {creando && (
        <Panel titulo="Nueva deuda" className="deudas__nueva">
          <FormularioDeuda alCrear={manejarDeudaCreada} alCancelar={() => setCreando(false)} />
        </Panel>
      )}

      {error && (
        <p className="mensaje-error" role="alert">
          No se pudieron cargar las deudas: {error}
        </p>
      )}

      {cargando && <p className="deudas__vacio" aria-live="polite">Cargando deudas…</p>}

      {!cargando && !error && deudas.length === 0 && !creando && (
        <p className="deudas__vacio">Todavía no tiene deudas registradas. Use «Agregar deuda» para empezar.</p>
      )}

      <div className="tarjetas" aria-busy={cargando}>
        {deudas.map((deuda, posicion) => {
          // Un estado desconocido se muestra tal cual en vez de romper la página.
          const { texto, estilo } = PRESENTACION_ESTADO[deuda.estado] ?? { texto: deuda.estado, estilo: 'pendiente' }
          const tieneSaldo = deuda.montoPendiente > 0
          return (
            <Panel key={deuda.id} indice={posicion}>
              <div className="tarjeta__titulo">
                <b>{deuda.nombre}</b>
                <Chip estado={estilo}>{texto}</Chip>
              </div>
              <p className="deuda__tipo">
                {nombreTipo(deuda.tipo)}
                {deuda.esRecurrente && <span className="deuda__recurrente">· recurrente</span>}
              </p>
              <BarraProgreso
                porcentaje={deuda.porcentajePagado}
                estado={estilo}
                retraso={posicion * 0.1}
                etiqueta={`Pagado de ${deuda.nombre}`}
              />
              <div className="tarjeta__cifras">
                <span className="num">
                  {formatearColones(deuda.montoPendiente)} de {formatearColones(deuda.montoTotal)}
                </span>
                <span>vence {formatearFecha(deuda.fechaVencimiento)}</span>
              </div>

              {tieneSaldo && (
                <button
                  className="filtro deuda__pagar"
                  type="button"
                  aria-expanded={deudaEnPago === deuda.id}
                  onClick={() => manejarClicPagar(deuda.id)}
                >
                  {deudaEnPago === deuda.id ? 'Cerrar' : 'Registrar pago'}
                </button>
              )}
              {tieneSaldo && deudaEnPago === deuda.id && (
                <FormularioPago
                  deuda={deuda}
                  alPagar={manejarPagoRegistrado}
                  alFallar={manejarPagoFallido}
                  alCancelar={() => setDeudaEnPago(null)}
                />
              )}
            </Panel>
          )
        })}
      </div>
    </section>
  )
}
