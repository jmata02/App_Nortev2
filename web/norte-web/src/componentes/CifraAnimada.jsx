import { useEffect, useState } from 'react'
import { formatearColones, prefiereMenosMovimiento } from '../utilidades/formato.js'

const DURACION_MS = 1400

/**
 * Muestra una cifra que "cuenta" desde cero hasta su valor. El valor final viene del API;
 * los números intermedios son solo animación de pantalla, no un cálculo de dinero.
 */
export default function CifraAnimada({ valor, formato = formatearColones, className = '' }) {
  const sinAnimacion = prefiereMenosMovimiento()
  const [mostrado, setMostrado] = useState(0)

  useEffect(() => {
    if (sinAnimacion) return undefined
    let cuadro
    const inicio = performance.now()
    const avanzar = (ahora) => {
      const progreso = Math.min((ahora - inicio) / DURACION_MS, 1)
      const suavizado = 1 - Math.pow(1 - progreso, 4)
      // Los pasos intermedios se muestran enteros para que no parpadeen decimales; el último
      // es el valor exacto del API.
      setMostrado(progreso === 1 ? valor : Math.round(valor * suavizado))
      if (progreso < 1) cuadro = requestAnimationFrame(avanzar)
    }
    cuadro = requestAnimationFrame(avanzar)
    return () => cancelAnimationFrame(cuadro)
  }, [valor, sinAnimacion])

  return <span className={`num ${className}`}>{formato(sinAnimacion ? valor : mostrado)}</span>
}
