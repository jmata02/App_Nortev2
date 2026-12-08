// Formato para mostrar datos. No calcula dinero: solo da forma a lo que manda el API.

// Decimales solo si el monto los tiene: ₡1 000 se ve igual, pero ₡999,99 no se redondea a
// ₡1 000 (eso hacía que una meta incompleta pareciera completa).
const formatoColones = new Intl.NumberFormat('es-CR', {
  style: 'currency',
  currency: 'CRC',
  minimumFractionDigits: 0,
  maximumFractionDigits: 2,
})

export const formatearColones = (monto) => formatoColones.format(monto)

const formatoMiles = new Intl.NumberFormat('es-CR', { maximumFractionDigits: 1 })

/** "₡98k": para los ejes de las gráficas. Debajo de mil se muestra completo ("₡500", no "₡1k"). */
export const formatearColonesCorto = (monto) =>
  Math.abs(monto) < 1000 ? formatearColones(monto) : `₡${formatoMiles.format(monto / 1000)}k`

export const formatearEntero = (valor) => Math.round(valor).toLocaleString('es-CR')

export const iniciales = (nombre = '') =>
  nombre
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((parte) => parte[0]?.toUpperCase() ?? '')
    .join('')

export const prefiereMenosMovimiento = () =>
  typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
