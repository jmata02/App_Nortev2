import { solicitar } from './clienteHttp.js'

export const listarMovimientos = (filtros = {}) => {
  const parametros = new URLSearchParams()

  Object.entries(filtros).forEach(([clave, valor]) => {
    if (valor) parametros.set(clave, valor)
  })

  const consulta = parametros.toString()

  return solicitar(`/api/movimientos${consulta ? `?${consulta}` : ''}`)
}

export const crearMovimiento = (movimiento) =>
  solicitar('/api/movimientos', {
    metodo: 'POST',
    cuerpo: movimiento,
  })

export const editarMovimiento = (id, movimiento) =>
  solicitar(`/api/movimientos/${id}`, {
    metodo: 'PUT',
    cuerpo: movimiento,
  })

export const eliminarMovimiento = (id) =>
  solicitar(`/api/movimientos/${id}`, {
    metodo: 'DELETE',
  })