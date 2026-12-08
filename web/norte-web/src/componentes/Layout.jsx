import { useEffect, useRef } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { cerrarSesion, obtenerUsuario } from '../api/clienteHttp.js'
import { cantidadAlertas$, recargarPresupuestos } from '../reactivo/almacenFinanciero.js'
import { useObservable } from '../reactivo/useObservable.js'
import { iniciales } from '../utilidades/formato.js'
import Icono from './Icono.jsx'
import Logo from './Logo.jsx'
import './Layout.css'

const SECCIONES = [
  { ruta: '/dashboard', nombre: 'Dashboard', icono: 'dashboard' },
  { ruta: '/movimientos', nombre: 'Movimientos', icono: 'movimientos' },
  { ruta: '/deudas', nombre: 'Deudas y pagos', icono: 'deudas' },
  { ruta: '/presupuestos', nombre: 'Presupuestos', icono: 'presupuestos' },
  { ruta: '/metas', nombre: 'Metas de ahorro', icono: 'metas' },
  { ruta: '/categorias', nombre: 'Categorías', icono: 'categorias' },
]

export default function Layout() {
  const navegar = useNavigate()
  const ubicacion = useLocation()
  const usuario = obtenerUsuario()
  // Paradigma reactivo: el menú siempre está a la vista, así que el contador de alertas de
  // presupuesto cambia solo en cualquier página cuando otro módulo publica un gasto.
  const cantidadAlertas = useObservable(cantidadAlertas$, 0)

  // Al cambiar de página se piden de nuevo los presupuestos, por si cambiaron fuera de esta
  // pestaña. En la primera página no: la carga inicial ya la hace el flujo (startWith).
  const esPrimeraPagina = useRef(true)
  useEffect(() => {
    if (esPrimeraPagina.current) {
      esPrimeraPagina.current = false
      return
    }
    recargarPresupuestos()
  }, [ubicacion.pathname])

  // Paradigma orientado a eventos: el clic en "Salir" borra la sesión y vuelve al acceso.
  const manejarCerrarSesion = () => {
    cerrarSesion()
    navegar('/iniciar-sesion', { replace: true })
  }

  return (
    <div className="app">
      <aside className="menu">
        <Logo />
        <nav className="menu__navegacion" aria-label="Secciones">
          {SECCIONES.map(({ ruta, nombre, icono }) => {
            const alertas = ruta === '/presupuestos' ? cantidadAlertas : 0
            const etiqueta = alertas > 0 ? `${nombre} (${alertas} ${alertas === 1 ? 'alerta' : 'alertas'})` : nombre
            return (
              // aria-label: en el celular el texto se oculta y solo queda el ícono.
              <NavLink key={ruta} to={ruta} className="enlace" aria-label={etiqueta} title={etiqueta}>
                <Icono nombre={icono} />
                <span>{nombre}</span>
                {alertas > 0 && (
                  <em className="enlace__alertas" aria-hidden="true">
                    {alertas}
                  </em>
                )}
              </NavLink>
            )
          })}
        </nav>
        <div className="menu__pie">
          <span className="avatar" aria-hidden="true">
            {iniciales(usuario?.nombre)}
          </span>
          <div className="menu__usuario">
            {usuario?.nombre}
            <small>{usuario?.correo}</small>
          </div>
          <button className="salir" type="button" onClick={manejarCerrarSesion}>
            Salir
          </button>
        </div>
      </aside>
      {/* La key hace que la animación de entrada se repita en cada página. */}
      <main className="contenido" key={ubicacion.pathname}>
        <Outlet />
      </main>
    </div>
  )
}
