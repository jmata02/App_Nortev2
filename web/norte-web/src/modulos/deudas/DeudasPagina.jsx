import { useEffect, useState } from 'react'
import { desactivarDeuda, listarDeudas, reactivarDeuda } from '../../api/deudasApi.js'
import { BarraProgreso, Chip } from '../../componentes/Indicadores.jsx'
import Panel from '../../componentes/Panel.jsx'
import { publicarCambio } from '../../reactivo/almacenFinanciero.js'
import { formatearColones } from '../../utilidades/formato.js'
import Confirmacion from './Confirmacion.jsx'
import { formatearFecha } from './fechas.js'
import FormularioDeuda from './FormularioDeuda.jsx'
import FormularioPago from './FormularioPago.jsx'
import HistorialPagos from './HistorialPagos.jsx'
import { nombreTipo } from './tiposDeuda.js'
import './Deudas.css'

// Cómo se ve cada estado de la propuesta: al día, pendiente o atrasado.
const PRESENTACION_ESTADO = {
  AlDia: { texto: 'Al día', estilo: 'ok' },
  Pendiente: { texto: 'Pendiente', estilo: 'pendiente' },
  Atrasado: { texto: 'Atrasado', estilo: 'alerta' },
}

const FILTROS = [
  { activas: true, nombre: 'Activas' },
  { activas: false, nombre: 'Inactivas' },
]

/**
 * Deudas y pagos recurrentes (Carlos). La página solo presenta lo que manda el API: el estado,
 * el porcentaje pagado y el saldo después de un pago o una edición los calcula el backend.
 */
export default function DeudasPagina() {
  const [deudas, setDeudas] = useState([])
  const [verActivas, setVerActivas] = useState(true)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState(null)
  const [aviso, setAviso] = useState(null)
  const [version, setVersion] = useState(0)
  const [creando, setCreando] = useState(false)
  // Lo que está abierto en una tarjeta: { id, tipo: 'pago' | 'editar' | 'desactivar' | 'reactivar' }.
  const [accion, setAccion] = useState(null)
  // Historiales abiertos (ids). Van aparte de `accion` para que el historial siga visible mientras
  // se registra un pago y se actualice cuando el pago se guarda.
  const [historiales, setHistoriales] = useState(() => new Set())

  // Carga (y recarga cuando cambia `version` o el filtro).
  useEffect(() => {
    let vigente = true
    listarDeudas(verActivas)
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
  }, [version, verActivas])

  const recargar = () => setVersion((anterior) => anterior + 1)
  const estaAbierta = (deudaId, tipo) => accion?.id === deudaId && accion.tipo === tipo

  // Paradigma orientado a eventos: cada clic abre (o cierra) una acción en su tarjeta.
  const manejarClicAccion = (deudaId, tipo) => {
    setAviso(null)
    setAccion((actual) => (actual?.id === deudaId && actual.tipo === tipo ? null : { id: deudaId, tipo }))
  }

  // Paradigma orientado a eventos: el clic en "Ver historial" abre o cierra la lista de esa deuda.
  const manejarClicHistorial = (deudaId) =>
    setHistoriales((actuales) => {
      const nuevos = new Set(actuales)
      if (nuevos.has(deudaId)) nuevos.delete(deudaId)
      else nuevos.add(deudaId)
      return nuevos
    })

  const manejarCambioFiltro = (activas) => {
    setAccion(null)
    setAviso(null)
    if (activas !== verActivas) setCargando(true) // se muestra "Cargando…" mientras llega la otra lista
    setVerActivas(activas)
  }

  // Después de un cambio se reemplaza la tarjeta con la deuda que devolvió el servidor, se pide la
  // lista de nuevo y se publica el cambio en el flujo reactivo: le llega a quien esté suscrito
  // (hoy, el Dashboard cuando está en pantalla), sin que esta página sepa quién escucha.
  const aplicarCambio = (deudaActualizada, tipo) => {
    setDeudas((actuales) => actuales.map((d) => (d.id === deudaActualizada.id ? deudaActualizada : d)))
    setAccion(null)
    recargar()
    publicarCambio({ tipo, deudaId: deudaActualizada.id })
  }

  // Si algo falla (por ejemplo un 409 porque llegó un pago o el cargo automático), se cierra la
  // acción, se recarga la lista con los datos reales y se muestra el mensaje del API.
  const manejarFallo = (mensaje) => {
    setAccion(null)
    setAviso(mensaje)
    recargar()
  }

  const confirmarActivacion = async (deuda, activar) => {
    try {
      const actualizada = activar
        ? await reactivarDeuda(deuda.id, deuda.version)
        : await desactivarDeuda(deuda.id, deuda.version)
      aplicarCambio(actualizada, activar ? 'deuda-reactivada' : 'deuda-desactivada')
    } catch (e) {
      manejarFallo(e.message)
    }
  }

  const manejarDeudaCreada = () => {
    setCreando(false)
    if (!verActivas) setVerActivas(true) // la deuda nueva está activa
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
          <FormularioDeuda alGuardar={manejarDeudaCreada} alCancelar={() => setCreando(false)} />
        </Panel>
      )}

      <div className="filtros">
        {FILTROS.map(({ activas, nombre }) => (
          <button
            key={nombre}
            className="filtro"
            type="button"
            aria-pressed={verActivas === activas}
            onClick={() => manejarCambioFiltro(activas)}
          >
            {nombre}
          </button>
        ))}
      </div>

      {aviso && (
        <p className="mensaje-error" role="alert">
          {aviso}
        </p>
      )}

      {error && (
        <p className="mensaje-error" role="alert">
          No se pudieron cargar las deudas: {error}
        </p>
      )}

      {cargando && <p className="deudas__vacio" aria-live="polite">Cargando deudas…</p>}

      {!cargando && !error && deudas.length === 0 && !creando && (
        <p className="deudas__vacio">
          {verActivas
            ? 'Todavía no tiene deudas activas. Use «Agregar deuda» para empezar.'
            : 'No tiene deudas desactivadas.'}
        </p>
      )}

      <div className="tarjetas" aria-busy={cargando}>
        {deudas.map((deuda, posicion) => {
          // Un estado desconocido se muestra tal cual en vez de romper la página.
          const { texto, estilo } = deuda.esActiva
            ? (PRESENTACION_ESTADO[deuda.estado] ?? { texto: deuda.estado, estilo: 'pendiente' })
            : { texto: 'Inactiva', estilo: 'pendiente' }
          const tieneSaldo = deuda.montoPendiente > 0
          return (
            <Panel key={deuda.id} indice={posicion} className={deuda.esActiva ? '' : 'deuda--inactiva'}>
              <div className="tarjeta__titulo">
                <b>{deuda.nombre}</b>
                <Chip estado={estilo}>{texto}</Chip>
              </div>
              <p className="deuda__tipo">
                {nombreTipo(deuda.tipo)} · {deuda.categoriaNombre ?? 'Sin categoría'}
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

              <div className="deuda__botones">
                {deuda.esActiva && tieneSaldo && (
                  <button
                    className="filtro"
                    type="button"
                    aria-expanded={estaAbierta(deuda.id, 'pago')}
                    onClick={() => manejarClicAccion(deuda.id, 'pago')}
                  >
                    {estaAbierta(deuda.id, 'pago') ? 'Cerrar' : 'Registrar pago'}
                  </button>
                )}
                {deuda.esActiva && (
                  <button
                    className="filtro"
                    type="button"
                    aria-expanded={estaAbierta(deuda.id, 'editar')}
                    onClick={() => manejarClicAccion(deuda.id, 'editar')}
                  >
                    Editar
                  </button>
                )}
                <button
                  className="filtro"
                  type="button"
                  aria-expanded={historiales.has(deuda.id)}
                  aria-controls={`historial-${deuda.id}`}
                  onClick={() => manejarClicHistorial(deuda.id)}
                >
                  {historiales.has(deuda.id) ? 'Ocultar historial' : 'Ver historial'}
                </button>
                <button
                  className="filtro"
                  type="button"
                  aria-expanded={estaAbierta(deuda.id, deuda.esActiva ? 'desactivar' : 'reactivar')}
                  onClick={() => manejarClicAccion(deuda.id, deuda.esActiva ? 'desactivar' : 'reactivar')}
                >
                  {deuda.esActiva ? 'Desactivar' : 'Reactivar'}
                </button>
              </div>

              {historiales.has(deuda.id) && (
                <HistorialPagos key={deuda.version} id={`historial-${deuda.id}`} deudaId={deuda.id} />
              )}

              {deuda.esActiva && tieneSaldo && estaAbierta(deuda.id, 'pago') && (
                <FormularioPago
                  deuda={deuda}
                  alPagar={(actualizada) => aplicarCambio(actualizada, 'pago-deuda')}
                  alFallar={recargar}
                  alCancelar={() => setAccion(null)}
                />
              )}

              {estaAbierta(deuda.id, 'editar') && (
                <div className="formulario-pago">
                  <FormularioDeuda
                    deuda={deuda}
                    alGuardar={(actualizada) => aplicarCambio(actualizada, 'deuda-editada')}
                    alFallar={manejarFallo}
                    alCancelar={() => setAccion(null)}
                  />
                </div>
              )}

              {estaAbierta(deuda.id, 'desactivar') && (
                <Confirmacion
                  titulo={`¿Desactivar «${deuda.nombre}»?`}
                  textoConfirmar="Desactivar"
                  alConfirmar={() => confirmarActivacion(deuda, false)}
                  alCancelar={() => setAccion(null)}
                >
                  <p>
                    Dejará de admitir pagos y edición
                    {deuda.esRecurrente && ', y Norte no registrará sus cargos automáticos'}. No se borra nada:
                    su historial se conserva y puede reactivarla cuando quiera.
                  </p>
                </Confirmacion>
              )}

              {estaAbierta(deuda.id, 'reactivar') && (
                <Confirmacion
                  titulo={`¿Reactivar «${deuda.nombre}»?`}
                  textoConfirmar="Reactivar"
                  alConfirmar={() => confirmarActivacion(deuda, true)}
                  alCancelar={() => setAccion(null)}
                >
                  {deuda.esRecurrente ? (
                    <p>
                      Los meses en pausa no se cobran. Si el vencimiento ya pasó, se moverá al próximo mes que caiga hoy
                      o después, y el saldo volverá al monto total. Si el nuevo vencimiento es hoy, el cargo automático
                      se registrará en menos de una hora.
                    </p>
                  ) : (
                    <p>La deuda vuelve tal como estaba: el mismo saldo y el mismo vencimiento.</p>
                  )}
                </Confirmacion>
              )}
            </Panel>
          )
        })}
      </div>
    </section>
  )
}
