import { Navigate, Outlet, useLocation } from 'react-router'
import { hasRole, homeFor, useSession } from '@/shared/auth/session'

/**
 * Guardas de ruta. Son UX, NO seguridad: evitan pintar una pantalla que la API va a rechazar.
 * Aunque alguien las salte (devtools, llamar a la API a mano), la API responde 401/403 igual.
 *
 * Se usan como "rutas de layout" (sin path): envuelven a sus hijas y pintan <Outlet /> si dejan pasar.
 */

/** Exige sesión. Sin ella → /login, recordando en el state la página que se quería abrir. */
export function RequireAuth() {
  const session = useSession()
  const location = useLocation()

  if (!session) return <Navigate to="/login" replace state={{ from: location }} />
  return <Outlet />
}

/**
 * Exige un rol. Sin él → a la página de inicio de SU rol (ej. un Customer que abre "/" va a /envios).
 * Va siempre dentro de RequireAuth, así que aquí ya hay sesión.
 */
export function RequireRole({ role }: { role: string }) {
  const session = useSession()

  if (!hasRole(session, role)) return <Navigate to={homeFor(session)} replace />
  return <Outlet />
}
