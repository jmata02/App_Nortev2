import { useEffect, useState } from 'react'
import { listarCategorias } from '../../api/categoriasApi.js'
import { actualizarDeuda, crearDeuda } from '../../api/deudasApi.js'
import { formatearColones } from '../../utilidades/formato.js'
import Confirmacion from './Confirmacion.jsx'
import { formatearFecha, hoyComoTexto } from './fechas.js'
import { nombreTipo, TIPOS_DEUDA } from './tiposDeuda.js'
import { esMontoValido } from './validaciones.js'

const DATOS_VACIOS = { nombre: '', tipo: 'TarjetaCredito', categoriaId: '', montoTotal: '', fechaVencimiento: '', esRecurrente: false }

// Al editar, el formulario arranca con los datos actuales de la deuda.
const datosDe = (deuda) =>
  deuda
    ? {
        nombre: deuda.nombre,
        tipo: deuda.tipo,
        categoriaId: deuda.categoriaId ?? '',
        montoTotal: String(deuda.montoTotal),
        fechaVencimiento: deuda.fechaVencimiento,
        esRecurrente: deuda.esRecurrente,
      }
    : DATOS_VACIOS

/** Aviso temprano en la web, igual a las reglas del API (que son las que mandan). */
function validar(datos) {
  if (!datos.nombre.trim()) return { campo: 'nombre', mensaje: 'Escriba el nombre de la deuda.' }
  if (!datos.categoriaId) return { campo: 'categoriaId', mensaje: 'Elija la categoría de gasto.' }
  if (!esMontoValido(datos.montoTotal))
    return { campo: 'montoTotal', mensaje: 'Escriba un monto mayor que cero, con hasta dos decimales.' }
  if (!datos.fechaVencimiento) return { campo: 'fechaVencimiento', mensaje: 'Indique la fecha de vencimiento.' }
  if (datos.esRecurrente && datos.fechaVencimiento < hoyComoTexto())
    return { campo: 'fechaVencimiento', mensaje: 'Una deuda recurrente necesita el próximo vencimiento (hoy o después).' }
  return null
}

/**
 * Qué campos cambió el usuario, con el valor anterior y el nuevo ya listos para mostrar.
 * Solo compara y da formato: el saldo nuevo lo calcula el API.
 */
function cambiosEntre(deuda, datos, categorias) {
  const nombreCategoria = (id) => categorias.find((c) => c.id === id)?.nombre ?? 'Sin categoría'
  const siNo = (valor) => (valor ? 'Sí' : 'No')
  // Se compara el valor guardado (el id de la categoría, no su nombre) y se formatea solo para mostrar.
  const campos = [
    ['Nombre', deuda.nombre, datos.nombre.trim()],
    ['Tipo', deuda.tipo, datos.tipo, nombreTipo],
    ['Categoría', deuda.categoriaId ?? '', datos.categoriaId, nombreCategoria],
    ['Monto total', deuda.montoTotal, Number(datos.montoTotal), formatearColones],
    ['Vencimiento', deuda.fechaVencimiento, datos.fechaVencimiento, formatearFecha],
    ['Pago recurrente', deuda.esRecurrente, datos.esRecurrente, siNo],
  ]
  return campos
    .filter(([, antes, despues]) => antes !== despues)
    .map(([campo, antes, despues, formato = (v) => v]) => ({ campo, antes: formato(antes), despues: formato(despues) }))
}

/**
 * Formulario para registrar o editar una deuda. Paradigma orientado a eventos: onChange por campo
 * (incluida la casilla "recurrente") y onSubmit que valida. Al crear, llama al API de una vez.
 * Al editar, primero muestra la lista de cambios y solo el clic en Confirmar llama al API.
 * Props: deuda (solo al editar), alGuardar(deuda), alFallar(mensaje) (solo al editar), alCancelar().
 */
export default function FormularioDeuda({ deuda, alGuardar, alFallar, alCancelar }) {
  const esEdicion = Boolean(deuda)
  const prefijo = esEdicion ? `deuda-${deuda.id}` : 'deuda'
  const [datos, setDatos] = useState(() => datosDe(deuda))
  const [categorias, setCategorias] = useState([])
  const [error, setError] = useState(null)
  const [errorCategorias, setErrorCategorias] = useState(null) // aparte: no se borra al escribir
  const [enviando, setEnviando] = useState(false)
  const [cambios, setCambios] = useState(null) // lista que se muestra en la confirmación

  // Solo categorías de gasto del catálogo existente.
  useEffect(() => {
    let vigente = true
    listarCategorias('Gasto')
      .then((lista) => vigente && setCategorias(lista))
      .catch((e) => vigente && setErrorCategorias(`No se pudieron cargar las categorías: ${e.message}`))
    return () => {
      vigente = false
    }
  }, [])

  const manejarCambio = (evento) => {
    const { name, value, type, checked } = evento.target
    setDatos((anteriores) => ({ ...anteriores, [name]: type === 'checkbox' ? checked : value }))
    setError(null)
  }

  const datosParaEnviar = () => ({ ...datos, nombre: datos.nombre.trim(), montoTotal: Number(datos.montoTotal) })

  const manejarEnvio = async (evento) => {
    evento.preventDefault()
    const problema = validar(datos)
    if (problema) {
      setError(problema)
      return
    }

    if (esEdicion) {
      const lista = cambiosEntre(deuda, datos, categorias)
      if (lista.length === 0) {
        setError({ campo: null, mensaje: 'No hay cambios para guardar.' })
        return
      }
      setCambios(lista)
      return
    }

    setEnviando(true)
    try {
      alGuardar(await crearDeuda(datosParaEnviar()))
    } catch (e) {
      setError({ campo: null, mensaje: e.message })
      setEnviando(false)
    }
  }

  // Clic en Confirmar: se envía la edición con la versión que llegó con la deuda.
  const manejarConfirmar = async () => {
    try {
      alGuardar(await actualizarDeuda(deuda.id, { ...datosParaEnviar(), version: deuda.version }))
    } catch (e) {
      // 409: otro cambio llegó primero. La página recarga la lista y muestra el aviso.
      alFallar(e.message)
    }
  }

  if (cambios) {
    return (
      <Confirmacion
        titulo="¿Guardar estos cambios?"
        textoConfirmar="Confirmar"
        alConfirmar={manejarConfirmar}
        alCancelar={() => setCambios(null)}
      >
        <ul className="confirmacion__cambios">
          {cambios.map(({ campo, antes, despues }) => (
            <li key={campo}>
              <b>{campo}:</b> <span className="confirmacion__antes">{antes}</span> → <span>{despues}</span>
            </li>
          ))}
        </ul>
        <p className="campo__ayuda">Lo ya pagado se mantiene: el saldo nuevo lo calcula Norte al guardar.</p>
      </Confirmacion>
    )
  }

  const idError = `${prefijo}-error`
  const describir = (campo) => (error?.campo === campo ? idError : undefined)

  return (
    <form className="formulario-deuda" onSubmit={manejarEnvio} noValidate>
      <div className="campo">
        <label htmlFor={`${prefijo}-nombre`}>Nombre</label>
        <input
          id={`${prefijo}-nombre`}
          name="nombre"
          maxLength={100}
          placeholder="Tarjeta Visa, préstamo del carro…"
          value={datos.nombre}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'nombre'}
          aria-describedby={describir('nombre')}
          autoFocus
        />
      </div>

      <div className="campo">
        <label htmlFor={`${prefijo}-tipo`}>Tipo</label>
        <select id={`${prefijo}-tipo`} name="tipo" value={datos.tipo} onChange={manejarCambio}>
          {TIPOS_DEUDA.map(({ valor, nombre }) => (
            <option key={valor} value={valor}>
              {nombre}
            </option>
          ))}
        </select>
      </div>

      <div className="campo">
        <label htmlFor={`${prefijo}-categoria`}>Categoría</label>
        <select
          id={`${prefijo}-categoria`}
          name="categoriaId"
          value={datos.categoriaId}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'categoriaId'}
          aria-describedby={describir('categoriaId')}
        >
          <option value="">Elija una categoría</option>
          {categorias.map(({ id, nombre }) => (
            <option key={id} value={id}>
              {nombre}
            </option>
          ))}
        </select>
      </div>

      <div className="campo">
        <label htmlFor={`${prefijo}-monto`}>Monto total</label>
        <input
          id={`${prefijo}-monto`}
          name="montoTotal"
          type="number"
          inputMode="decimal"
          min="0.01"
          step="0.01"
          value={datos.montoTotal}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'montoTotal'}
          aria-describedby={describir('montoTotal')}
        />
      </div>

      <div className="campo">
        <label htmlFor={`${prefijo}-vence`}>Vencimiento</label>
        <input
          id={`${prefijo}-vence`}
          name="fechaVencimiento"
          type="date"
          min={datos.esRecurrente ? hoyComoTexto() : undefined}
          value={datos.fechaVencimiento}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'fechaVencimiento'}
          aria-describedby={describir('fechaVencimiento')}
        />
      </div>

      <label className="deudas__casilla">
        <input type="checkbox" name="esRecurrente" checked={datos.esRecurrente} onChange={manejarCambio} />
        <span>
          Es un pago recurrente
          <small>Cada mes, al vencer, Norte registra el pago automático y pasa al mes siguiente.</small>
        </span>
      </label>

      <p id={idError} className="mensaje-error" role="alert">
        {error?.mensaje ?? errorCategorias}
      </p>

      <div className="deudas__acciones">
        <button className="boton" type="submit" disabled={enviando}>
          {enviando ? 'Guardando…' : esEdicion ? 'Revisar cambios' : 'Guardar deuda'}
        </button>
        <button className="filtro" type="button" onClick={alCancelar} disabled={enviando}>
          Cancelar
        </button>
      </div>
    </form>
  )
}
