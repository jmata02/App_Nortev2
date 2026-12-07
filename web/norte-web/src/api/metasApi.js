import { solicitar } from './clienteHttp.js'

export const listarMetas = () =>
  solicitar('/api/metas')

export const crearMeta = (meta) =>
  solicitar('/api/metas', {
    metodo: 'POST',
    cuerpo: meta,
  })

export const editarMeta = (id, meta) =>
  solicitar(`/api/metas/${id}`, {
    metodo: 'PUT',
    cuerpo: meta,
  })

export const registrarAporte = (id, aporte) =>
  solicitar(`/api/metas/${id}/aportes`, {
    metodo: 'POST',
    cuerpo: aporte,
  })

export const eliminarMeta = (id) =>
  solicitar(`/api/metas/${id}`, {
    metodo: 'DELETE',
  })