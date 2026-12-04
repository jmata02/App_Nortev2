import { useEffect, useState } from 'react'
import { listarCategorias } from '../../api/categoriasApi.js'
import { definirPresupuesto } from '../../api/presupuestosApi.js'
import { BarraProgreso, Chip } from '../../componentes/Indicadores.jsx'
import Panel from '../../componentes/Panel.jsx'
import {
  ACCIONES_CAMBIO,
  ESTADOS_PRESUPUESTO,
  TIPOS_CAMBIO,
  historialCambios$,
  presupuestosDelMes$,
  publicarCambio,
} from '../../reactivo/almacenFinanciero.js'
import { useObservable } from '../../reactivo/useObservable.js'
import { formatearColones } from '../../utilidades/formato.js'
import './Presupuestos.css'

const ESTILO_ESTADO = Object.freeze({
  [ESTADOS_PRESUPUESTO.NORMAL]: 'ok',
  [ESTADOS_PRESUPUESTO.CERCA_DEL_LIMITE]: 'pendiente',
  [ESTADOS_PRESUPUESTO.EXCEDIDO]: 'alerta',
})

// Fuera del componente: el mismo objeto en cada render (no reinicia useObservable).
const ESTADO_INICIAL = Object.freeze({ presupuestos: [], error: null, cargando: true })
const FORMULARIO_VACIO = Object.freeze({ categoriaId: '', montoLimite: '' })

// Solo da formato al porcentaje que manda el API (puede traer 2 decimales); no calcula nada.
const formatoPorcentaje = new Intl.NumberFormat('es-CR', { maximumFractionDigits: 2 })
const formatoHora = new Intl.DateTimeFormat('es-CR', { hour: '2-digit', minute: '2-digit', second: '2-digit' })

// Número positivo con máximo 2 decimales. Validar el formato no es calcular dinero.
const FORMATO_MONTO = /^\d+(\.\d{1,2})?$/

function validar(formulario) {
  if (!formulario.categoriaId) return { campo: 'categoriaId', mensaje: 'Elija una categoría.' }
  const texto = formulario.montoLimite.trim()
  if (!texto) return { campo: 'montoLimite', mensaje: 'Escriba el límite del mes.' }
  if (!FORMATO_MONTO.test(texto)) return { campo: 'montoLimite', mensaje: 'El límite debe ser un número con máximo 2 decimales.' }
  if (!(Number(texto) > 0)) return { campo: 'montoLimite', mensaje: 'El límite debe ser mayor que cero.' }
  return null
}

/**
 * Página de Presupuestos (Mauricio).
 * - Lista: suscrita a presupuestosDelMes$ (paradigma reactivo).
 * - Formulario: manejadores onClick, onChange y onSubmit (paradigma orientado a eventos).
 */
export default function PresupuestosPagina() {
  // Paradigma reactivo: la página no pide la lista; se suscribe y se redibuja cuando el flujo emite.
  const { presupuestos, error, cargando } = useObservable(presupuestosDelMes$, ESTADO_INICIAL)
  const historial = useObservable(historialCambios$, [])

  const [esFormularioVisible, setEsFormularioVisible] = useState(false)
  const [categorias, setCategorias] = useState([])
  const [errorCategorias, setErrorCategorias] = useState(null)
  const [formulario, setFormulario] = useState(FORMULARIO_VACIO)
  const [errorFormulario, setErrorFormulario] = useState(null)
  const [estaGuardando, setEstaGuardando] = useState(false)

  // Categorías de gasto para el <select>, como en CategoriasPagina.
  useEffect(() => {
    let estaMontada = true
    listarCategorias('Gasto')
      .then((datos) => {
        if (!estaMontada) return
        setCategorias(datos)
        setErrorCategorias(null)
      })
      .catch((e) => estaMontada && setErrorCategorias(e.message))
    return () => {
      estaMontada = false
    }
  }, [])

  // Paradigma orientado a eventos: el clic muestra u oculta el formulario.
  const manejarClicDefinir = () => {
    setEsFormularioVisible((visible) => !visible)
    setErrorFormulario(null)
  }

  // Paradigma orientado a eventos: cada cambio actualiza el campo y limpia el error.
  const manejarCambio = (evento) => {
    const { name, value } = evento.target
    setFormulario((anterior) => ({ ...anterior, [name]: value }))
    setErrorFormulario(null)
  }

  // Paradigma orientado a eventos: el envío valida, llama al API y publica el cambio.
  const manejarEnvio = async (evento) => {
    evento.preventDefault()
    const problema = validar(formulario)
    if (problema) {
      setErrorFormulario(problema)
      return
    }

    setEstaGuardando(true)
    try {
      const { categoriaId, montoLimite } = formulario
      await definirPresupuesto({ categoriaId, montoLimite: Number(montoLimite.trim()) })

      // Frontera eventos → reactivo: aquí termina el evento y empieza la propagación.
      // La página NO actualiza su lista a mano (no hay setPresupuestos): se entera por
      // presupuestosDelMes$, igual que cualquier otro suscriptor. Quien publica no sabe quién escucha.
      publicarCambio({ tipo: TIPOS_CAMBIO.PRESUPUESTO, accion: ACCIONES_CAMBIO.DEFINIDO, categoriaId })

      setFormulario(FORMULARIO_VACIO)
      setEsFormularioVisible(false)
    } catch (e) {
      setErrorFormulario({ campo: null, mensaje: e.message })
    } finally {
      setEstaGuardando(false)
    }
  }

  const ultimoCambio = historial[0]
  const tienePresupuestos = presupuestos.length > 0

  return (
    <section>
      <div className="cabecera">
        <div>
          <h1>Presupuestos</h1>
          <p>Lo planeado contra lo gastado este mes.</p>
        </div>
        <button
          className="accion"
          type="button"
          onClick={manejarClicDefinir}
          aria-expanded={esFormularioVisible}
          aria-controls="formulario-presupuesto"
        >
          {esFormularioVisible ? 'Cerrar formulario' : '+ Definir presupuesto'}
        </button>
      </div>

      {/* Evidencia visible del flujo reactivo: cuenta lo que llegó por historialCambios$. */}
      <p className="presupuestos__historial" aria-live="polite">
        {ultimoCambio
          ? `Actualizado solo: ${historial.length} ${historial.length === 1 ? 'cambio recibido' : 'cambios recibidos'} · último: ${ultimoCambio.tipo} a las ${formatoHora.format(ultimoCambio.recibidoEn)}`
          : 'Escuchando cambios: la lista se actualiza sola.'}
      </p>

      {esFormularioVisible && (
        <Panel titulo="Definir presupuesto" detalle="mes actual" className="presupuestos__panel-formulario">
          <form id="formulario-presupuesto" className="presupuestos__formulario" onSubmit={manejarEnvio} noValidate>
            <div className="campo">
              <label htmlFor="categoriaId">Categoría de gasto</label>
              <select
                id="categoriaId"
                name="categoriaId"
                value={formulario.categoriaId}
                onChange={manejarCambio}
                aria-invalid={errorFormulario?.campo === 'categoriaId'}
              >
                <option value="">Elija una categoría</option>
                {categorias.map((categoria) => (
                  <option key={categoria.id} value={categoria.id}>
                    {categoria.nombre}
                  </option>
                ))}
              </select>
            </div>

            <div className="campo">
              <label htmlFor="montoLimite">Límite del mes (₡)</label>
              <input
                id="montoLimite"
                name="montoLimite"
                type="number"
                step="0.01"
                min="0.01"
                inputMode="decimal"
                value={formulario.montoLimite}
                onChange={manejarCambio}
                aria-invalid={errorFormulario?.campo === 'montoLimite'}
              />
            </div>

            <button className="boton presupuestos__guardar" type="submit" disabled={estaGuardando}>
              {estaGuardando ? 'Guardando…' : 'Guardar'}
            </button>

            {errorCategorias && (
              <p className="mensaje-error presupuestos__mensaje" role="alert">
                No se pudieron cargar las categorías: {errorCategorias}
              </p>
            )}
            {errorFormulario && (
              <p className="mensaje-error presupuestos__mensaje" role="alert">
                {errorFormulario.mensaje}
              </p>
            )}
          </form>
        </Panel>
      )}

      {error && (
        <p className="mensaje-error" role="alert">
          No se pudieron cargar los presupuestos: {error}
        </p>
      )}

      {cargando && <p className="presupuestos__aviso">Cargando presupuestos…</p>}

      {!cargando && !error && !tienePresupuestos && (
        <p className="presupuestos__aviso">
          Todavía no hay presupuestos este mes. Use «+ Definir presupuesto» para ponerle un límite a una categoría.
        </p>
      )}

      <div className="tarjetas">
        {presupuestos.map((presupuesto, posicion) => {
          const estilo = ESTILO_ESTADO[presupuesto.estado] ?? 'ok'
          return (
            <Panel key={presupuesto.id} indice={posicion}>
              <div className="tarjeta__titulo">
                <b>{presupuesto.categoria}</b>
                <Chip estado={estilo}>{formatoPorcentaje.format(presupuesto.porcentajeUsado)} %</Chip>
              </div>
              <BarraProgreso
                porcentaje={presupuesto.porcentajeUsado}
                estado={estilo}
                retraso={posicion * 0.1}
                etiqueta={`Uso de ${presupuesto.categoria}`}
              />
              <div className="tarjeta__cifras">
                <span className="num">{formatearColones(presupuesto.gastado)} gastado</span>
                <span className="num">límite {formatearColones(presupuesto.montoLimite)}</span>
              </div>
            </Panel>
          )
        })}
      </div>
    </section>
  )
}
