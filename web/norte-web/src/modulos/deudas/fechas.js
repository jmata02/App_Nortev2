// Fechas sin hora del módulo Deudas. El API manda y recibe 'AAAA-MM-DD' (DateOnly).

const dosDigitos = (numero) => String(numero).padStart(2, '0')

/** Hoy en el calendario del usuario, como 'AAAA-MM-DD' (para el máximo y mínimo de los campos de fecha). */
export function hoyComoTexto() {
  const ahora = new Date()
  return `${ahora.getFullYear()}-${dosDigitos(ahora.getMonth() + 1)}-${dosDigitos(ahora.getDate())}`
}

const formatoCorto = new Intl.DateTimeFormat('es-CR', { day: 'numeric', month: 'short' })
const formatoConAnio = new Intl.DateTimeFormat('es-CR', { day: 'numeric', month: 'short', year: 'numeric' })

/** '2026-12-20' → '20 dic' (con el año si no es el actual). Se arma en hora local para que no cambie de día. */
export function formatearFecha(texto) {
  const [anio, mes, dia] = texto.split('-').map(Number)
  const fecha = new Date(anio, mes - 1, dia)
  return (anio === new Date().getFullYear() ? formatoCorto : formatoConAnio).format(fecha)
}
