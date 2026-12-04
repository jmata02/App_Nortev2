// Tipos de deuda del API (enum TipoDeuda) con el nombre que ve el usuario.
export const TIPOS_DEUDA = [
  { valor: 'TarjetaCredito', nombre: 'Tarjeta de crédito' },
  { valor: 'Prestamo', nombre: 'Préstamo' },
  { valor: 'Mensualidad', nombre: 'Mensualidad' },
  { valor: 'Suscripcion', nombre: 'Suscripción' },
  { valor: 'Otro', nombre: 'Otro' },
]

export const nombreTipo = (tipo) => TIPOS_DEUDA.find((t) => t.valor === tipo)?.nombre ?? tipo
