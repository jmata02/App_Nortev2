import { useEffect, useMemo, useState } from 'react'
import { listarCategorias } from '../../api/categoriasApi.js'
import { desactivarDeuda, listarDeudas, reactivarDeuda } from '../../api/deudasApi.js'
import { BarraProgreso, Chip } from '../../componentes/Indicadores.jsx'
import Panel from '../../componentes/Panel.jsx'
import { ACCIONES_CAMBIO, publicarCambio, TIPOS_CAMBIO } from '../../reactivo/almacenFinanciero.js'
import { formatearColones } from '../../utilidades/formato.js'
import Confirmacion from './Confirmacion.jsx'
import { formatearFecha } from './fechas.js'
import FormularioDeuda from './FormularioDeuda.jsx'
import FormularioPago from './FormularioPago.jsx'
import HistorialPagos from './HistorialPagos.jsx'
import { nombreTipo, TIPOS_DEUDA } from './tiposDeuda.js'
import './Deudas.css'

// Cómo se ve cada estado de la propuesta: al día, pendiente o atrasado.
const PRESENTACION_ESTADO = {
  AlDia: { texto: 'Al día', estilo: 'ok' },
  Pendiente: { texto: 'Pendiente', estilo: 'pendiente' },
  Atrasado: { texto: 'Atrasado', estilo: 'alerta' },
}

// Filtros sobre la lista ya cargada. '' = todos; SIN_CATEGORIA = deudas viejas sin categoría.
const SIN_CATEGORIA = 'sin-categoria'
const FILTROS_VACIOS = { estado: '', categoria: '', tipo: '' }

/** ¿La deuda pasa los tres filtros? Usa el estado que calculó el API (la web no lo recalcula). */
function cumpleFiltros(deuda, { estado, categoria, tipo }) {
  if (estado && deuda.estado !== estado) return false
  if (categoria === SIN_CATEGORIA && deuda.categoriaId) return false
  if (categoria && categoria !== SIN_CATEGORIA && deuda.categoriaId !== categoria) return false
  if (tipo && deuda.tipo !== tipo) return false
  return true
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
  // Viven en la página: se mantienen al recargar la lista y al cambiar entre activas e inactivas.
  const [filtros, setFiltros] = useState(FILTROS_VACIOS)
  const [categorias, setCategorias] = useState([])

  // Categorías de gasto para el filtro. Si la consulta falla, se usan las que traen las deudas
  // cargadas (cada una ya trae categoriaId y categoriaNombre), así el filtro sigue sirviendo.
  useEffect(() => {
    let vigente = true
    listarCategorias('Gasto')
      .then((lista) => vigente && setCategorias(lista))
      .catch(() => vigente && setCategorias(null))
    return () => {
      vigente = false
    }
  }, [])
  const opcionesCategoria = useMemo(() => {
    if (categorias) return categorias
    const vistas = new Map(deudas.filter((d) => d.categoriaId).map((d) => [d.categoriaId, d.categoriaNombre]))
    return [...vistas].map(([id, nombre]) => ({ id, nombre }))
  }, [categorias, deudas])

  const deudasVisibles = useMemo(() => deudas.filter((d) => cumpleFiltros(d, filtros)), [deudas, filtros])
  const hayFiltros = Object.values(filtros).some(Boolean)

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

  // Paradigma orientado a eventos: cada onChange de un filtro actualiza solo ese campo; la lista
  // visible se recalcula sola (useMemo) sin volver a pedir datos al API.
  const manejarCambioFiltroLista = (evento) => {
    const { name, value } = evento.target
    setFiltros((anteriores) => ({ ...anteriores, [name]: value }))
  }

  // Paradigma orientado a eventos: el clic en "Limpiar filtros" vuelve a mostrar todas las deudas.
  const manejarClicLimpiar = () => setFiltros(FILTROS_VACIOS)

  const manejarCambioFiltro = (activas) => {
    setAccion(null)
    setAviso(null)
    setHistoriales(new Set()) // la otra lista empieza con los historiales cerrados
    if (activas !== verActivas) setCargando(true) // se muestra "Cargando…" mientras llega la otra lista
    setVerActivas(activas)
  }

  // Después de un cambio se reemplaza la tarjeta con la deuda que devolvió el servidor, se pide la
  // lista de nuevo y se publica el cambio en el flujo reactivo: le llega a quien esté suscrito
  // (hoy, el Dashboard cuando está en pantalla), sin que esta página sepa quién escucha.
  const aplicarCambio = (deudaActualizada, accion) => {
    setDeudas((actuales) => actuales.map((d) => (d.id === deudaActualizada.id ? deudaActualizada : d)))
    setAccion(null)
    recargar()
    publicarCambio({ tipo: TIPOS_CAMBIO.DEUDA, accion, deudaId: deudaActualizada.id })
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
      aplicarCambio(actualizada, activar ? ACCIONES_CAMBIO.REACTIVADO : ACCIONES_CAMBIO.DESACTIVADO)
    } catch (e) {
      manejarFallo(e.message)
    }
  }

  const manejarDeudaCreada = () => {
    setCreando(false)
    if (!verActivas) setVerActivas(true) // la deuda nueva está activa
    recargar()
    publicarCambio({ tipo: TIPOS_CAMBIO.DEUDA, accion: ACCIONES_CAMBIO.CREADO })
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

      <div className="deudas__filtros" role="group" aria-label="Filtrar deudas">
        <div className="campo">
          <label htmlFor="filtro-estado">Estado</label>
          <select id="filtro-estado" name="estado" value={filtros.estado} onChange={manejarCambioFiltroLista}>
            <option value="">Todos</option>
            {Object.entries(PRESENTACION_ESTADO).map(([valor, { texto }]) => (
              <option key={valor} value={valor}>
                {texto}
              </option>
            ))}
          </select>
        </div>
        <div className="campo">
          <label htmlFor="filtro-categoria">Categoría</label>
          <select id="filtro-categoria" name="categoria" value={filtros.categoria} onChange={manejarCambioFiltroLista}>
            <option value="">Todas</option>
            {opcionesCategoria.map(({ id, nombre }) => (
              <option key={id} value={id}>
                {nombre}
              </option>
            ))}
            <option value={SIN_CATEGORIA}>Sin categoría</option>
          </select>
        </div>
        <div className="campo">
          <label htmlFor="filtro-tipo">Tipo</label>
          <select id="filtro-tipo" name="tipo" value={filtros.tipo} onChange={manejarCambioFiltroLista}>
            <option value="">Todos</option>
            {TIPOS_DEUDA.map(({ valor, nombre }) => (
              <option key={valor} value={valor}>
                {nombre}
              </option>
            ))}
          </select>
        </div>
        <button className="filtro deudas__limpiar" type="button" onClick={manejarClicLimpiar} disabled={!hayFiltros}>
          Limpiar filtros
        </button>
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

      {!cargando && !error && deudas.length > 0 && deudasVisibles.length === 0 && (
        <p className="deudas__vacio" role="status">
          Ninguna deuda coincide con los filtros.{' '}
          <button className="deudas__enlace" type="button" onClick={manejarClicLimpiar}>
            Limpiar filtros
          </button>
        </p>
      )}

      <div className="tarjetas" aria-busy={cargando}>
        {deudasVisibles.map((deuda, posicion) => {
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
                  aria-controls={historiales.has(deuda.id) ? `historial-${deuda.id}` : undefined}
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
                  alPagar={(actualizada) => aplicarCambio(actualizada, ACCIONES_CAMBIO.PAGADO)}
                  alFallar={recargar}
                  alCancelar={() => setAccion(null)}
                />
              )}

              {estaAbierta(deuda.id, 'editar') && (
                <div className="formulario-pago">
                  <FormularioDeuda
                    deuda={deuda}
                    alGuardar={(actualizada) => aplicarCambio(actualizada, ACCIONES_CAMBIO.EDITADO)}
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
