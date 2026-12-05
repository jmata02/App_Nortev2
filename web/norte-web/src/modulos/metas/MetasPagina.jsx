import { useEffect, useState } from 'react'
import { debounceTime, filter } from 'rxjs'
import {
  listarMetas,
  crearMeta,
  editarMeta,
  registrarAporte,
  eliminarMeta,
} from '../../api/metasApi.js'
import { Anillo, BarraProgreso, Chip } from '../../componentes/Indicadores.jsx'
import Panel from '../../componentes/Panel.jsx'
import {
  publicarCambio,
  cambiosFinancieros$,
  TIPOS_CAMBIO,
  ACCIONES_CAMBIO,
} from '../../reactivo/almacenFinanciero.js'
import './Metas.css'

// VISTA PREVIA DEL DISEÑO (responsable del módulo: Jessica).
// TODO (Jessica): cambiar METAS_EJEMPLO por metasApi.js y agregar el formulario de aporte.
// La forma de estos datos es solo una PROPUESTA de contrato: acordarla y ajustarla al DTO
// real. El porcentaje lo calcula el backend (MetaAhorro.PorcentajeAvance).

const formatoMonto = new Intl.NumberFormat('es-CR', {
  style: 'currency',
  currency: 'CRC',
  minimumFractionDigits: 0,
  maximumFractionDigits: 2,
})

const formatoFecha = new Intl.DateTimeFormat('es-CR', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})

function mostrarFecha(fecha) {
  return formatoFecha.format(new Date(`${fecha}T00:00:00`))
}

function fechaActual() {
  const fecha = new Date()
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')

  return `${anio}-${mes}-${dia}`
}

function formularioVacio() {
  return {
    nombre: '',
    montoObjetivo: '',
    fechaLimite: '',
  }
}

function aporteVacio() {
  return {
    monto: '',
    fecha: fechaActual(),
  }
}

function montoValido(monto) {
  return /^\d+(\.\d{1,2})?$/.test(monto) &&
    Number.isFinite(Number(monto)) &&
    Number(monto) > 0
}

function notificarCambio(accion) {
  publicarCambio({
    tipo: TIPOS_CAMBIO.META,
    accion,
    categoriaId: null,
  })
}

export default function MetasPagina() {
  const [metas, setMetas] = useState([])
  const [formulario, setFormulario] = useState(formularioVacio)
  const [aporte, setAporte] = useState(aporteVacio)
  const [metaSeleccionada, setMetaSeleccionada] = useState(null)
  const [modo, setModo] = useState(null)
  const [cargando, setCargando] = useState(true)
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState(null)
  const [errorFormulario, setErrorFormulario] = useState(null)
  const [mensaje, setMensaje] = useState('')
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let vigente = true

    listarMetas()
      .then((datos) => {
        if (!vigente) return

        setMetas(datos)
        setError(null)
        setCargando(false)
      })
      .catch((e) => {
        if (!vigente) return

        setError(e.message)
        setCargando(false)
      })

    return () => {
      vigente = false
    }
  }, [version])

  useEffect(() => {
    const suscripcion = cambiosFinancieros$
      .pipe(
        filter((cambio) =>
          cambio.tipo === TIPOS_CAMBIO.META ||
          cambio.tipo === TIPOS_CAMBIO.GASTO ||
          cambio.tipo === TIPOS_CAMBIO.INGRESO,
        ),
        debounceTime(300),
      )
      .subscribe(() => {
        setCargando(true)
        setVersion((anterior) => anterior + 1)
      })

    return () => suscripcion.unsubscribe()
  }, [])

  const recargar = () => {
    setCargando(true)
    setVersion((anterior) => anterior + 1)
  }

  const manejarNueva = () => {
    setMetaSeleccionada(null)
    setFormulario(formularioVacio())
    setErrorFormulario(null)
    setMensaje('')
    setModo('nueva')
  }

  const manejarEditar = (meta) => {
    setMetaSeleccionada(meta)

    setFormulario({
      nombre: meta.nombre,
      montoObjetivo: String(meta.montoObjetivo),
      fechaLimite: meta.fechaLimite,
    })

    setErrorFormulario(null)
    setMensaje('')
    setModo('editar')
  }

  const manejarAporte = (meta) => {
    setMetaSeleccionada(meta)
    setAporte(aporteVacio())
    setErrorFormulario(null)
    setMensaje('')
    setModo('aporte')
  }

  const manejarCancelar = () => {
    setModo(null)
    setMetaSeleccionada(null)
    setErrorFormulario(null)
  }

  const manejarCambio = (evento) => {
    const { name, value } = evento.target

    setFormulario((anterior) => ({
      ...anterior,
      [name]: value,
    }))

    setErrorFormulario(null)
  }

  const manejarCambioAporte = (evento) => {
    const { name, value } = evento.target

    setAporte((anterior) => ({
      ...anterior,
      [name]: value,
    }))

    setErrorFormulario(null)
  }

  const manejarEnvio = async (evento) => {
    evento.preventDefault()

    if (!formulario.nombre.trim()) {
      setErrorFormulario('Ingresá el nombre de la meta.')
      return
    }

    if (!montoValido(formulario.montoObjetivo)) {
      setErrorFormulario(
        'Ingresá un monto mayor que cero y con máximo dos decimales.',
      )
      return
    }

    if (!formulario.fechaLimite) {
      setErrorFormulario('Seleccioná la fecha límite.')
      return
    }

    setGuardando(true)
    setErrorFormulario(null)

    const datos = {
      nombre: formulario.nombre.trim(),
      montoObjetivo: Number(formulario.montoObjetivo),
      fechaLimite: formulario.fechaLimite,
    }

    try {
      if (modo === 'editar') {
        await editarMeta(metaSeleccionada.id, datos)
        notificarCambio(ACCIONES_CAMBIO.EDITADO)
        setMensaje('Meta actualizada correctamente.')
      } else {
        await crearMeta(datos)
        notificarCambio(ACCIONES_CAMBIO.CREADO)
        setMensaje('Meta registrada correctamente.')
      }

      manejarCancelar()
    } catch (e) {
      setErrorFormulario(e.message)
    } finally {
      setGuardando(false)
    }
  }

  const manejarEnvioAporte = async (evento) => {
    evento.preventDefault()

    if (!montoValido(aporte.monto)) {
      setErrorFormulario(
        'Ingresá un aporte mayor que cero y con máximo dos decimales.',
      )
      return
    }

    if (!aporte.fecha) {
      setErrorFormulario('Seleccioná la fecha del aporte.')
      return
    }

    setGuardando(true)
    setErrorFormulario(null)

    try {
      const actualizada = await registrarAporte(
        metaSeleccionada.id,
        {
          monto: Number(aporte.monto),
          fecha: aporte.fecha,
        },
      )

      notificarCambio(ACCIONES_CAMBIO.EDITADO)

      setMensaje(
        actualizada.estaCompletada
          ? '¡Felicidades! Alcanzaste tu meta de ahorro.'
          : 'Aporte registrado correctamente.',
      )

      manejarCancelar()
    } catch (e) {
      setErrorFormulario(e.message)
    } finally {
      setGuardando(false)
    }
  }

  const manejarEliminar = async (meta) => {
    if (!window.confirm(
      '¿Deseás eliminar esta meta y sus aportes registrados?',
    )) return

    setGuardando(true)
    setError(null)
    setMensaje('')

    try {
      await eliminarMeta(meta.id)

      notificarCambio(ACCIONES_CAMBIO.ELIMINADO)

      if (metaSeleccionada?.id === meta.id)
        manejarCancelar()

      setMensaje('Meta eliminada correctamente.')
    } catch (e) {
      setError(e.message)
    } finally {
      setGuardando(false)
    }
  }

  return (
    <section>
      <div className="cabecera">
        <div>
          <h1>Metas de ahorro</h1>
          <p>Objetivos y su avance.</p>
        </div>

        <button
          className="accion"
          type="button"
          disabled={guardando}
          onClick={modo ? manejarCancelar : manejarNueva}
          aria-expanded={Boolean(modo)}
        >
          {modo ? 'Cerrar formulario' : '+ Nueva meta'}
        </button>
      </div>

      {mensaje && (
        <p className="metas__mensaje" role="status">
          {mensaje}
        </p>
      )}

      {(modo === 'nueva' || modo === 'editar') && (
        <Panel
          titulo={modo === 'editar' ? 'Editar meta' : 'Nueva meta'}
          className="metas__panel"
        >
          <form
            className="metas__formulario"
            onSubmit={manejarEnvio}
            noValidate
          >
            <div className="campo metas__ancho">
              <label htmlFor="nombreMeta">Nombre de la meta</label>
              <input
                id="nombreMeta"
                name="nombre"
                type="text"
                maxLength={100}
                value={formulario.nombre}
                onChange={manejarCambio}
                disabled={guardando}
                placeholder="Ej. Vacaciones"
              />
            </div>

            <div className="campo">
              <label htmlFor="montoObjetivo">Monto objetivo (₡)</label>
              <input
                id="montoObjetivo"
                name="montoObjetivo"
                type="number"
                min="0.01"
                step="0.01"
                value={formulario.montoObjetivo}
                onChange={manejarCambio}
                disabled={guardando}
                placeholder="0.00"
              />
            </div>

            <div className="campo">
              <label htmlFor="fechaLimite">Fecha límite</label>
              <input
                id="fechaLimite"
                name="fechaLimite"
                type="date"
                value={formulario.fechaLimite}
                onChange={manejarCambio}
                disabled={guardando}
              />
            </div>

            {errorFormulario && (
              <p className="mensaje-error metas__ancho" role="alert">
                {errorFormulario}
              </p>
            )}

            <div className="metas__botones metas__ancho">
              <button
                className="accion"
                type="button"
                onClick={manejarCancelar}
                disabled={guardando}
              >
                Cancelar
              </button>

              <button
                className="boton"
                type="submit"
                disabled={guardando}
              >
                {guardando ? 'Guardando…' : 'Guardar meta'}
              </button>
            </div>
          </form>
        </Panel>
      )}

      {modo === 'aporte' && metaSeleccionada && (
        <Panel
          titulo="Registrar aporte"
          detalle={metaSeleccionada.nombre}
          className="metas__panel"
        >
          <form
            className="metas__formulario"
            onSubmit={manejarEnvioAporte}
            noValidate
          >
            <div className="campo">
              <label htmlFor="montoAporte">Monto del aporte (₡)</label>
              <input
                id="montoAporte"
                name="monto"
                type="number"
                min="0.01"
                step="0.01"
                value={aporte.monto}
                onChange={manejarCambioAporte}
                disabled={guardando}
                placeholder="0.00"
              />
            </div>

            <div className="campo">
              <label htmlFor="fechaAporte">Fecha del aporte</label>
              <input
                id="fechaAporte"
                name="fecha"
                type="date"
                value={aporte.fecha}
                onChange={manejarCambioAporte}
                disabled={guardando}
              />
            </div>

            {errorFormulario && (
              <p className="mensaje-error metas__ancho" role="alert">
                {errorFormulario}
              </p>
            )}

            <div className="metas__botones metas__ancho">
              <button
                className="accion"
                type="button"
                onClick={manejarCancelar}
                disabled={guardando}
              >
                Cancelar
              </button>

              <button
                className="boton"
                type="submit"
                disabled={guardando}
              >
                {guardando ? 'Guardando…' : 'Guardar aporte'}
              </button>
            </div>
          </form>
        </Panel>
      )}

      {error && (
        <div className="metas__panel">
          <p className="mensaje-error" role="alert">
            {error}
          </p>

          <button
            className="accion"
            type="button"
            onClick={recargar}
          >
            Reintentar
          </button>
        </div>
      )}

      {cargando && (
        <p className="metas__aviso">
          Cargando metas de ahorro…
        </p>
      )}

      {!cargando && !error && metas.length === 0 && (
        <Panel>
          <p className="metas__aviso">
            Todavía no tenés metas de ahorro. Creá tu primera meta
            y empezá a ahorrar para alcanzar tus objetivos.
          </p>
        </Panel>
      )}

      {!cargando && !error && (
        <div className="tarjetas metas__tarjetas">
          {metas.map((meta, posicion) => (
            <Panel key={meta.id} indice={posicion}>
              <div className="tarjeta__titulo">
                <div>
                  <div className="meta__nombre">
                    {meta.nombre}
                  </div>

                  <small className="meta__fecha">
                    Fecha límite: {mostrarFecha(meta.fechaLimite)}
                  </small>
                </div>

                <Anillo porcentaje={meta.porcentajeAvance} />
              </div>

              <div className="metas__estado">
                <Chip estado={meta.estaCompletada ? 'ok' : 'meta'}>
                  {meta.estaCompletada ? 'Completada' : 'En progreso'}
                </Chip>
              </div>

              <BarraProgreso
                porcentaje={Math.min(meta.porcentajeAvance, 100)}
                estado={meta.estaCompletada ? 'ok' : 'meta'}
                etiqueta={`Avance de ${meta.nombre}`}
              />

              <div className="tarjeta__cifras metas__cifras">
                <span className="num">
                  {formatoMonto.format(meta.montoAhorrado)} ahorrado
                </span>

                <span className="num">
                  Meta {formatoMonto.format(meta.montoObjetivo)}
                </span>
              </div>

              <div className="metas__acciones">
                <button
                  className="accion metas__aportar"
                  type="button"
                  onClick={() => manejarAporte(meta)}
                  disabled={guardando}
                >
                  + Aportar
                </button>

                <button
                  className="accion"
                  type="button"
                  onClick={() => manejarEditar(meta)}
                  disabled={guardando}
                >
                  Editar
                </button>

                <button
                  className="accion metas__eliminar"
                  type="button"
                  onClick={() => manejarEliminar(meta)}
                  disabled={guardando}
                >
                  Eliminar
                </button>
              </div>

              <details className="metas__historial">
                <summary>
                  Historial de aportes ({meta.aportes.length})
                </summary>

                {meta.aportes.length === 0 ? (
                  <p className="metas__aviso">
                    No hay aportes registrados.
                  </p>
                ) : (
                  <div>
                    {meta.aportes.map((registro) => (
                      <div
                        className="metas__aporte"
                        key={registro.id}
                      >
                        <span>
                          {mostrarFecha(registro.fecha)}
                        </span>

                        <span className="num ingreso">
                          +{formatoMonto.format(registro.monto)}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </details>
            </Panel>
          ))}
        </div>
      )}
    </section>
  )
}