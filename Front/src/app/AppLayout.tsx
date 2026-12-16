import { useState, type FormEvent } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { CompassIcon, LayoutGridIcon, LogInIcon, LogOutIcon, PackageIcon, SearchIcon, TruckIcon, ArchiveIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { cn } from '@/lib/utils'
import { Roles } from '@/shared/auth/roles'
import { endSession, hasRole, useSession, type Session } from '@/shared/auth/session'
import { normalizeTrackingNumber } from '@/shared/lib/format'

/**
 * access: quién ve el enlace. Ocultarlo es UX (no llevar a una pantalla que dará 403),
 * no seguridad: eso lo hacen las guardas de ruta y, de verdad, la API.
 */
const NAV_ITEMS = [
  { to: '/', label: 'Dashboard', icon: LayoutGridIcon, end: true, access: Roles.Admin },
  { to: '/envios', label: 'Envíos', icon: TruckIcon, end: false, access: 'session' },
  { to: '/rastreo', label: 'Rastreo', icon: CompassIcon, end: false, access: 'public' },
  { to: '/entregas', label: 'Entregas', icon: ArchiveIcon, end: false, access: Roles.Admin },
] as const

function canSee(access: (typeof NAV_ITEMS)[number]['access'], session: Session | null) {
  if (access === 'public') return true
  if (access === 'session') return session !== null
  return hasRole(session, access)
}

/**
 * Estructura que comparten todas las páginas: barra lateral + barra superior.
 * <Outlet /> es el "hueco" donde React Router pinta la página de la ruta actual.
 */
export function AppLayout() {
  return (
    <div className="flex min-h-svh">
      <Sidebar />
      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar />
        <main className="mx-auto w-full max-w-[1600px] flex-1 px-8 py-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

function Sidebar() {
  const session = useSession()

  return (
    <aside className="sticky top-0 flex h-svh w-60 shrink-0 flex-col border-r bg-sidebar">
      <div className="flex h-16 items-center gap-2.5 border-b px-5">
        <div className="flex size-9 items-center justify-center rounded-lg bg-primary text-primary-foreground">
          <PackageIcon className="size-5" />
        </div>
        <div className="leading-tight">
          <div className="font-bold">ParcelFlow</div>
          <div className="text-[11px] font-semibold tracking-wider text-muted-foreground uppercase">Logística MX</div>
        </div>
      </div>

      <nav className="flex flex-col gap-1 p-3">
        {NAV_ITEMS.filter((item) => canSee(item.access, session)).map(({ to, label, icon: Icon, end }) => (
          <NavLink
            key={to}
            to={to}
            end={end}
            className={({ isActive }) =>
              cn(
                'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                isActive
                  ? 'bg-sidebar-accent text-sidebar-accent-foreground'
                  : 'text-muted-foreground hover:bg-muted hover:text-foreground',
              )
            }
          >
            <Icon className="size-4" />
            {label}
          </NavLink>
        ))}
      </nav>
    </aside>
  )
}

function Topbar() {
  const navigate = useNavigate()
  const session = useSession()
  const [query, setQuery] = useState('')

  // Buscador global: con sesión lleva al detalle del envío; sin sesión, al rastreo público
  // (el detalle trae datos personales y exige login).
  function onSubmit(event: FormEvent) {
    event.preventDefault()
    const trackingNumber = normalizeTrackingNumber(query)
    if (!trackingNumber) return
    navigate(session ? `/envios/${trackingNumber}` : `/rastreo/${trackingNumber}`)
    setQuery('')
  }

  return (
    <header className="sticky top-0 z-10 flex h-16 items-center justify-between gap-6 border-b bg-white/90 px-8 backdrop-blur">
      <form onSubmit={onSubmit} className="relative w-full max-w-md" role="search">
        <SearchIcon className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          placeholder="Buscar por número de guía…"
          className="h-9 bg-muted/50 pl-9"
          aria-label="Buscar por número de guía"
        />
      </form>

      {session ? (
        <UserMenu session={session} />
      ) : (
        <Button asChild variant="outline">
          <Link to="/login">
            <LogInIcon /> Iniciar sesión
          </Link>
        </Button>
      )}
    </header>
  )
}

function UserMenu({ session }: { session: Session }) {
  const isAdmin = hasRole(session, Roles.Admin)

  // endSession vacía token y caché. Si la página actual es protegida, RequireAuth manda a /login;
  // si es pública (/rastreo) se queda donde está, ya como visitante.
  return (
    <div className="flex items-center gap-3">
      <div className="flex size-9 items-center justify-center rounded-full bg-secondary text-sm font-semibold text-secondary-foreground uppercase">
        {session.email.slice(0, 2)}
      </div>
      <div className="text-sm leading-tight">
        <div className="font-semibold">{session.email}</div>
        <div className="text-muted-foreground">{isAdmin ? 'Administrador' : 'Cliente'}</div>
      </div>
      <Button variant="ghost" size="icon" onClick={endSession} aria-label="Cerrar sesión" title="Cerrar sesión">
        <LogOutIcon />
      </Button>
    </div>
  )
}
