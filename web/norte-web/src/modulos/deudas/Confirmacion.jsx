import { useState } from 'react'

/**
 * Pide confirmación antes de una acción que cambia la deuda. Paradigma orientado a eventos:
 * solo el clic en Confirmar llama a `alConfirmar` (que hace la petición al API); Cancelar no
 * envía nada.
 * Props: titulo, children (explicación), textoConfirmar, alConfirmar() (async), alCancelar().
 */
export default function Confirmacion({ titulo, children, textoConfirmar = 'Confirmar', alConfirmar, alCancelar }) {
  const [enviando, setEnviando] = useState(false)

  const manejarConfirmar = async () => {
    setEnviando(true)
    try {
      await alConfirmar()
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="confirmacion" role="alertdialog" aria-labelledby="confirmacion-titulo">
      <p id="confirmacion-titulo" className="confirmacion__titulo">
        {titulo}
      </p>
      <div className="confirmacion__detalle">{children}</div>
      <div className="deudas__acciones">
        <button className="boton" type="button" onClick={manejarConfirmar} disabled={enviando} autoFocus>
          {enviando ? 'Guardando…' : textoConfirmar}
        </button>
        <button className="filtro" type="button" onClick={alCancelar} disabled={enviando}>
          Cancelar
        </button>
      </div>
    </div>
  )
}
