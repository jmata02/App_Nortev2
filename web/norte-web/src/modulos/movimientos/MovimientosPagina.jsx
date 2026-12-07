import { useEffect, useState } from 'react'
import { listarCategorias } from '../../api/categoriasApi.js'
import {
  listarMovimientos,
  crearMovimiento,
  editarMovimiento,
  eliminarMovimiento,
} from '../../api/movimientosApi.js'
import FilaMovimiento from '../../componentes/FilaMovimiento.jsx'
import Panel from '../../componentes/Panel.jsx'
import {
  publicarCambio,
  TIPOS_CAMBIO,
  ACCIONES_CAMBIO,
} from '../../reactivo/almacenFinanciero.js'
import './Movimientos.css'


// VISTA PREVIA DEL DISEÑO (responsable del módulo: Jessica).
// TODO (Jessica): cambiar MOVIMIENTOS_EJEMPLO por movimientosApi.js, agregar el formulario
// con onSubmit/onChange y llamar a publicarCambio(...) después de guardar. El filtro de abajo
// es provisional (filtra en la web): cambiarlo por el filtro del API por fecha, categoría y
// tipo, con su propio manejador. La forma de los datos es una PROPUESTA de contrato.
const FILTROS = [
  { valor: '', nombre: 'Todos' },
  { valor: 'Ingreso', nombre: 'Ingresos' },
  { valor: 'Gasto', nombre: 'Gastos' },
]

const FILTROS_VACIOS = {
  tipo: '',
  categoriaId: '',
  desde: '',
  hasta: '',
}

const formatoFecha = new Intl.DateTimeFormat('es-CR', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})

const formatoMonto = new Intl.NumberFormat('es-CR', {
  style: 'currency',
  currency: 'CRC',
  minimumFractionDigits: 0,
  maximumFractionDigits: 2,
})

function fechaActual() {
  const fecha = new Date()
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')

  return `${anio}-${mes}-${dia}`
}

function formularioVacio() {
  return {
    tipo: 'Gasto',
    categoriaId: '',
    monto: '',
    fecha: fechaActual(),
    descripcion: '',
  }
}

function validar(formulario) {
  if (!formulario.categoriaId)
    return 'Seleccioná una categoría.'

  if (!/^\d+(\.\d{1,2})?$/.test(formulario.monto))
    return 'Ingresá un monto con máximo dos decimales.'

  if (Number(formulario.monto) <= 0)
    return 'El monto debe ser mayor que cero.'

  if (!formulario.fecha)
    return 'Seleccioná la fecha del movimiento.'

  if (formulario.descripcion.length > 250)
    return 'La descripción no puede superar los 250 caracteres.'

  return null
}

function notificarCambio(movimiento, accion) {
  publicarCambio({
    tipo: movimiento.tipo === 'Ingreso'
      ? TIPOS_CAMBIO.INGRESO
      : TIPOS_CAMBIO.GASTO,
    accion,
    categoriaId: movimiento.categoriaId,
    fecha: movimiento.fecha,
  })
}

export default function MovimientosPagina() {
  const [movimientos, setMovimientos] = useState([])
  const [categorias, setCategorias] = useState([])
  const [filtros, setFiltros] = useState(FILTROS_VACIOS)
  const [formulario, setFormulario] = useState(formularioVacio)
  const [movimientoEditado, setMovimientoEditado] = useState(null)
  const [formularioVisible, setFormularioVisible] = useState(false)
  const [cargando, setCargando] = useState(true)
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState(null)
  const [errorCategorias, setErrorCategorias] = useState(null)
  const [errorFormulario, setErrorFormulario] = useState(null)
  const [mensaje, setMensaje] = useState('')
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let vigente = true

    listarCategorias()
      .then((datos) => {
        if (vigente) setCategorias(datos)
      })
      .catch((e) => {
        if (vigente) setErrorCategorias(e.message)
      })

    return () => {
      vigente = false
    }
  }, [])

  useEffect(() => {
    let vigente = true

    listarMovimientos(filtros)
      .then((datos) => {
        if (!vigente) return
        setMovimientos(datos)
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
  }, [filtros, version])

  const categoriasFormulario = categorias.filter(
    (categoria) => categoria.tipo === formulario.tipo,
  )

  const categoriasFiltro = categorias.filter(
    (categoria) => !filtros.tipo || categoria.tipo === filtros.tipo,
  )

  const recargar = () => {
    setCargando(true)
    setVersion((anterior) => anterior + 1)
  }

  const manejarNuevo = () => {
    setMovimientoEditado(null)
    setFormulario(formularioVacio())
    setErrorFormulario(null)
    setMensaje('')
    setFormularioVisible(true)
  }

  const manejarCancelar = () => {
    setFormularioVisible(false)
    setMovimientoEditado(null)
    setErrorFormulario(null)
  }

  const manejarCambio = (evento) => {
    const { name, value } = evento.target

    setFormulario((anterior) => ({
      ...anterior,
      [name]: value,
      ...(name === 'tipo' ? { categoriaId: '' } : {}),
    }))

    setErrorFormulario(null)
  }

  const manejarFiltroTipo = (tipo) => {
    setCargando(true)

    setFiltros((anterior) => ({
      ...anterior,
      tipo,
      categoriaId: '',
    }))
  }

  const manejarFiltro = (evento) => {
    const { name, value } = evento.target

    setCargando(true)
    setFiltros((anterior) => ({
      ...anterior,
      [name]: value,
    }))
  }

  const manejarLimpiarFiltros = () => {
    setCargando(true)
    setFiltros({ ...FILTROS_VACIOS })
  }

  const manejarEditar = (movimiento) => {
    setMovimientoEditado(movimiento)

    setFormulario({
      tipo: movimiento.tipo,
      categoriaId: movimiento.categoriaId,
      monto: String(movimiento.monto),
      fecha: movimiento.fecha,
      descripcion: movimiento.descripcion ?? '',
    })

    setMensaje('')
    setErrorFormulario(null)
    setFormularioVisible(true)
  }

  const manejarEnvio = async (evento) => {
    evento.preventDefault()

    const problema = validar(formulario)

    if (problema) {
      setErrorFormulario(problema)
      return
    }

    setGuardando(true)
    setErrorFormulario(null)

    const datos = {
      ...formulario,
      monto: Number(formulario.monto),
      descripcion: formulario.descripcion.trim() || null,
    }

    try {
      if (movimientoEditado) {
        const actualizado = await editarMovimiento(
          movimientoEditado.id,
          datos,
        )

        if (movimientoEditado.tipo !== actualizado.tipo) {
          notificarCambio(
            movimientoEditado,
            ACCIONES_CAMBIO.EDITADO,
          )
        }

        notificarCambio(actualizado, ACCIONES_CAMBIO.EDITADO)
        setMensaje('Movimiento actualizado correctamente.')
      } else {
        const creado = await crearMovimiento(datos)

        notificarCambio(creado, ACCIONES_CAMBIO.CREADO)
        setMensaje('Movimiento registrado correctamente.')
      }

      manejarCancelar()
      recargar()
    } catch (e) {
      setErrorFormulario(e.message)
    } finally {
      setGuardando(false)
    }
  }

  const manejarEliminar = async (movimiento) => {
    if (!window.confirm('¿Deseás eliminar este movimiento?'))
      return

    setGuardando(true)
    setError(null)
    setMensaje('')

    try {
      await eliminarMovimiento(movimiento.id)

      notificarCambio(movimiento, ACCIONES_CAMBIO.ELIMINADO)

      if (movimientoEditado?.id === movimiento.id)
        manejarCancelar()

      setMensaje('Movimiento eliminado correctamente.')
      recargar()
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
          <h1>Movimientos</h1>
          <p>Todos tus ingresos y gastos.</p>
        </div>

        <button
          className="accion"
          type="button"
          disabled={guardando}
          onClick={formularioVisible ? manejarCancelar : manejarNuevo}
          aria-expanded={formularioVisible}
        >
          {formularioVisible
            ? 'Cerrar formulario'
            : '+ Agregar movimiento'}
        </button>
      </div>

      {mensaje && (
        <p className="movimientos__mensaje" role="status">
          {mensaje}
        </p>
      )}

      {errorCategorias && (
        <p className="mensaje-error" role="alert">
          No se pudieron cargar las categorías: {errorCategorias}
        </p>
      )}

      {formularioVisible && (
        <Panel
          titulo={movimientoEditado
            ? 'Editar movimiento'
            : 'Nuevo movimiento'}
          className="movimientos__panel"
        >
          <form
            className="movimientos__formulario"
            onSubmit={manejarEnvio}
            noValidate
          >
            <div className="campo">
              <label htmlFor="tipoMovimiento">Tipo</label>
              <select
                id="tipoMovimiento"
                name="tipo"
                value={formulario.tipo}
                onChange={manejarCambio}
                disabled={guardando}
              >
                <option value="Gasto">Gasto</option>
                <option value="Ingreso">Ingreso</option>
              </select>
            </div>

            <div className="campo">
              <label htmlFor="categoriaMovimiento">Categoría</label>
              <select
                id="categoriaMovimiento"
                name="categoriaId"
                value={formulario.categoriaId}
                onChange={manejarCambio}
                disabled={guardando}
              >
                <option value="">Seleccioná una categoría</option>

                {categoriasFormulario.map((categoria) => (
                  <option key={categoria.id} value={categoria.id}>
                    {categoria.nombre}
                  </option>
                ))}
              </select>
            </div>

            <div className="campo">
              <label htmlFor="montoMovimiento">Monto (₡)</label>
              <input
                id="montoMovimiento"
                name="monto"
                type="number"
                min="0.01"
                step="0.01"
                value={formulario.monto}
                onChange={manejarCambio}
                disabled={guardando}
                placeholder="0.00"
              />
            </div>

            <div className="campo">
              <label htmlFor="fechaMovimiento">Fecha</label>
              <input
                id="fechaMovimiento"
                name="fecha"
                type="date"
                value={formulario.fecha}
                onChange={manejarCambio}
                disabled={guardando}
              />
            </div>

            <div className="campo movimientos__ancho">
              <label htmlFor="descripcionMovimiento">Descripción</label>
              <input
                id="descripcionMovimiento"
                name="descripcion"
                type="text"
                maxLength={250}
                value={formulario.descripcion}
                onChange={manejarCambio}
                disabled={guardando}
                placeholder="Descripción del movimiento (opcional)"
              />
            </div>

            {errorFormulario && (
              <p
                className="mensaje-error movimientos__ancho"
                role="alert"
              >
                {errorFormulario}
              </p>
            )}

            <div className="movimientos__botones movimientos__ancho">
              <button
                className="accion"
                type="button"
                disabled={guardando}
                onClick={manejarCancelar}
              >
                Cancelar
              </button>

              <button
                className="boton"
                type="submit"
                disabled={guardando}
              >
                {guardando ? 'Guardando…' : 'Guardar movimiento'}
              </button>
            </div>
          </form>
        </Panel>
      )}

      <div className="filtros">
        {FILTROS.map(({ valor, nombre }) => (
          <button
            key={nombre}
            className="filtro"
            type="button"
            aria-pressed={filtros.tipo === valor}
            onClick={() => manejarFiltroTipo(valor)}
          >
            {nombre}
          </button>
        ))}
      </div>

      <Panel className="movimientos__panel">
        <div className="movimientos__filtros">
          <div className="campo">
            <label htmlFor="filtroDesde">Desde</label>
            <input
              id="filtroDesde"
              name="desde"
              type="date"
              value={filtros.desde}
              onChange={manejarFiltro}
            />
          </div>

          <div className="campo">
            <label htmlFor="filtroHasta">Hasta</label>
            <input
              id="filtroHasta"
              name="hasta"
              type="date"
              value={filtros.hasta}
              onChange={manejarFiltro}
            />
          </div>

          <div className="campo">
            <label htmlFor="filtroCategoria">Categoría</label>
            <select
              id="filtroCategoria"
              name="categoriaId"
              value={filtros.categoriaId}
              onChange={manejarFiltro}
            >
              <option value="">Todas las categorías</option>

              {categoriasFiltro.map((categoria) => (
                <option key={categoria.id} value={categoria.id}>
                  {categoria.nombre}
                </option>
              ))}
            </select>
          </div>

          <button
            className="accion movimientos__limpiar"
            type="button"
            onClick={manejarLimpiarFiltros}
          >
            Limpiar filtros
          </button>
        </div>
      </Panel>

      <Panel titulo="Historial de movimientos">
        {error && (
          <div>
            <p className="mensaje-error" role="alert">{error}</p>
            <button className="accion" type="button" onClick={recargar}>
              Reintentar
            </button>
          </div>
        )}

        {cargando && (
          <p className="movimientos__aviso">
            Cargando movimientos…
          </p>
        )}

        {!cargando && !error && movimientos.length === 0 && (
          <p className="movimientos__aviso">
            No hay movimientos registrados para esta consulta.
          </p>
        )}

        {!cargando && !error && (
          <div className="lista">
            {movimientos.map((movimiento) => (
              <div
                className="movimientos__fila"
                key={movimiento.id}
              >
                <FilaMovimiento
                  {...movimiento}
                  descripcion={movimiento.descripcion || movimiento.categoria}
                  fecha={formatoFecha.format(
                    new Date(`${movimiento.fecha}T00:00:00`),
                  )}
                  formato={(monto) => formatoMonto.format(monto)}
                />

                <div className="movimientos__acciones">
                  <button
                    className="accion"
                    type="button"
                    disabled={guardando}
                    onClick={() => manejarEditar(movimiento)}
                  >
                    Editar
                  </button>

                  <button
                    className="accion movimientos__eliminar"
                    type="button"
                    disabled={guardando}
                    onClick={() => manejarEliminar(movimiento)}
                  >
                    Eliminar
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </Panel>
    </section>
  )
}