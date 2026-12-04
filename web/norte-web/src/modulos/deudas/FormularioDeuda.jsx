import { useState } from 'react'
import { crearDeuda } from '../../api/deudasApi.js'
import { hoyComoTexto } from './fechas.js'
import { TIPOS_DEUDA } from './tiposDeuda.js'
import { esMontoValido } from './validaciones.js'
const DATOS_INICIALES = { nombre: '', tipo: 'TarjetaCredito', montoTotal: '', fechaVencimiento: '', esRecurrente: false }

/** Aviso temprano en la web, igual a las reglas del API (que son las que mandan). */
function validar(datos) {
  if (!datos.nombre.trim()) return { campo: 'nombre', mensaje: 'Escriba el nombre de la deuda.' }
  if (!esMontoValido(datos.montoTotal))
    return { campo: 'montoTotal', mensaje: 'Escriba un monto mayor que cero, con hasta dos decimales.' }
  if (!datos.fechaVencimiento) return { campo: 'fechaVencimiento', mensaje: 'Indique la fecha de vencimiento.' }
  if (datos.esRecurrente && datos.fechaVencimiento < hoyComoTexto())
    return { campo: 'fechaVencimiento', mensaje: 'Una deuda recurrente necesita el próximo vencimiento (hoy o después).' }
  return null
}

/**
 * Formulario para registrar una deuda. Paradigma orientado a eventos: onChange por campo
 * (incluida la casilla "recurrente") y onSubmit que valida y llama al API.
 * Props: alCrear(deudaCreada), alCancelar().
 */
export default function FormularioDeuda({ alCrear, alCancelar }) {
  const [datos, setDatos] = useState(DATOS_INICIALES)
  const [error, setError] = useState(null)
  const [enviando, setEnviando] = useState(false)

  const manejarCambio = (evento) => {
    const { name, value, type, checked } = evento.target
    setDatos((anteriores) => ({ ...anteriores, [name]: type === 'checkbox' ? checked : value }))
    setError(null)
  }

  const manejarEnvio = async (evento) => {
    evento.preventDefault()
    const problema = validar(datos)
    if (problema) {
      setError(problema)
      return
    }

    setEnviando(true)
    try {
      const creada = await crearDeuda({ ...datos, nombre: datos.nombre.trim(), montoTotal: Number(datos.montoTotal) })
      alCrear(creada)
    } catch (e) {
      setError({ campo: null, mensaje: e.message })
      setEnviando(false)
    }
  }

  return (
    <form className="formulario-deuda" onSubmit={manejarEnvio} noValidate>
      <div className="campo">
        <label htmlFor="deuda-nombre">Nombre</label>
        <input
          id="deuda-nombre"
          name="nombre"
          maxLength={100}
          placeholder="Tarjeta Visa, préstamo del carro…"
          value={datos.nombre}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'nombre'}
          aria-describedby={error?.campo === 'nombre' ? 'deuda-error' : undefined}
          autoFocus
        />
      </div>

      <div className="campo">
        <label htmlFor="deuda-tipo">Tipo</label>
        <select id="deuda-tipo" name="tipo" value={datos.tipo} onChange={manejarCambio}>
          {TIPOS_DEUDA.map(({ valor, nombre }) => (
            <option key={valor} value={valor}>
              {nombre}
            </option>
          ))}
        </select>
      </div>

      <div className="campo">
        <label htmlFor="deuda-monto">Monto total</label>
        <input
          id="deuda-monto"
          name="montoTotal"
          type="number"
          inputMode="decimal"
          min="0.01"
          step="0.01"
          value={datos.montoTotal}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'montoTotal'}
          aria-describedby={error?.campo === 'montoTotal' ? 'deuda-error' : undefined}
        />
      </div>

      <div className="campo">
        <label htmlFor="deuda-vence">Vencimiento</label>
        <input
          id="deuda-vence"
          name="fechaVencimiento"
          type="date"
          min={datos.esRecurrente ? hoyComoTexto() : undefined}
          value={datos.fechaVencimiento}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'fechaVencimiento'}
          aria-describedby={error?.campo === 'fechaVencimiento' ? 'deuda-error' : undefined}
        />
      </div>

      <label className="deudas__casilla">
        <input type="checkbox" name="esRecurrente" checked={datos.esRecurrente} onChange={manejarCambio} />
        <span>
          Es un pago recurrente
          <small>Cada mes, al vencer, Norte registra el pago automático y pasa al mes siguiente.</small>
        </span>
      </label>

      <p id="deuda-error" className="mensaje-error" role="alert">
        {error?.mensaje}
      </p>

      <div className="deudas__acciones">
        <button className="boton" type="submit" disabled={enviando}>
          {enviando ? 'Guardando…' : 'Guardar deuda'}
        </button>
        <button className="filtro" type="button" onClick={alCancelar} disabled={enviando}>
          Cancelar
        </button>
      </div>
    </form>
  )
}
