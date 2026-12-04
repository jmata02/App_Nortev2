import { useState } from 'react'
import { registrarPago } from '../../api/deudasApi.js'
import { formatearColones } from '../../utilidades/formato.js'
import { hoyComoTexto } from './fechas.js'
import { esMontoValido } from './validaciones.js'

/**
 * Formulario para abonar a una deuda. Paradigma orientado a eventos: onChange actualiza los
 * campos y onSubmit valida, llama al API y avisa a la página con la deuda que devolvió el servidor.
 * Props: deuda, alPagar(deudaActualizada), alFallar(mensaje), alCancelar().
 */
export default function FormularioPago({ deuda, alPagar, alFallar, alCancelar }) {
  const [datos, setDatos] = useState({ monto: '', fecha: '' })
  const [error, setError] = useState(null) // { mensaje, campo: 'monto' | 'fecha' | null }
  const [enviando, setEnviando] = useState(false)
  const idCampo = (nombre) => `pago-${deuda.id}-${nombre}`

  const manejarCambio = (evento) => {
    const { name, value } = evento.target
    setDatos((anteriores) => ({ ...anteriores, [name]: value }))
    setError(null)
  }

  const manejarEnvio = async (evento) => {
    evento.preventDefault()
    if (!esMontoValido(datos.monto)) {
      setError({ mensaje: 'Escriba un monto mayor que cero, con hasta dos decimales.', campo: 'monto' })
      return
    }
    if (datos.fecha && datos.fecha > hoyComoTexto()) {
      setError({ mensaje: 'La fecha del pago no puede ser futura.', campo: 'fecha' })
      return
    }

    setEnviando(true)
    try {
      // Sin fecha, el API registra el pago con la de hoy.
      const deudaActualizada = await registrarPago(deuda.id, {
        monto: Number(datos.monto),
        fecha: datos.fecha || null,
      })
      alPagar(deudaActualizada)
    } catch (e) {
      // 400 (regla de negocio) o 409 (otro pago llegó primero): el mensaje lo da el API.
      setError({ mensaje: e.message, campo: null })
      setEnviando(false)
      alFallar(e.message)
    }
  }

  return (
    <form className="formulario-pago" onSubmit={manejarEnvio} noValidate>
      <div className="campo">
        <label htmlFor={idCampo('monto')}>Monto del pago</label>
        <input
          id={idCampo('monto')}
          name="monto"
          type="number"
          inputMode="decimal"
          min="0.01"
          step="0.01"
          value={datos.monto}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'monto'}
          aria-describedby={idCampo('ayuda')}
          autoFocus
        />
        <span id={idCampo('ayuda')} className="campo__ayuda">
          Saldo pendiente: {formatearColones(deuda.montoPendiente)}
        </span>
      </div>

      <div className="campo">
        <label htmlFor={idCampo('fecha')}>Fecha (opcional)</label>
        <input
          id={idCampo('fecha')}
          name="fecha"
          type="date"
          max={hoyComoTexto()}
          value={datos.fecha}
          onChange={manejarCambio}
          aria-invalid={error?.campo === 'fecha'}
          aria-describedby={idCampo('ayuda-fecha')}
        />
        <span id={idCampo('ayuda-fecha')} className="campo__ayuda">
          Si la deja vacía, se usa la de hoy.
        </span>
      </div>

      <p className="mensaje-error" role="alert">
        {error?.mensaje}
      </p>

      <div className="deudas__acciones">
        <button className="boton" type="submit" disabled={enviando}>
          {enviando ? 'Registrando…' : 'Registrar pago'}
        </button>
        <button className="filtro" type="button" onClick={alCancelar} disabled={enviando}>
          Cancelar
        </button>
      </div>
    </form>
  )
}
