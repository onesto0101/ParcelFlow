import { useSyncExternalStore } from 'react'
import { queryClient } from '@/shared/api/queryClient'
import { Roles } from './roles'

/**
 * Sesión del usuario: el token vive SOLO en memoria (una variable de este módulo).
 * Recargar la página (F5) o abrir otra pestaña = volver a iniciar sesión. Es el precio
 * aceptado a cambio de no dejar el token en localStorage/sessionStorage.
 *
 * No es un Context de React a propósito: http.ts (código normal, no un componente) necesita
 * leer el token y cerrar la sesión. Un almacén externo sirve a los dos mundos:
 *   - http.ts           → getValidToken() / endSession()
 *   - los componentes   → useSession(), que se re-renderiza cuando la sesión cambia.
 *
 * Los roles salen del JWT y son SOLO para la interfaz (qué menú pintar). La seguridad real
 * la pone la API: valida la firma y aplica las políticas en cada petición.
 */
export interface Session {
  token: string
  /** Cuándo caduca, en ms desde epoch (Date.now() + expiresIn del login). */
  expiresAt: number
  userId: string
  email: string
  roles: readonly string[]
}

let current: Session | null = null
const listeners = new Set<() => void>()

function emit() {
  for (const listener of listeners) listener()
}

/** Tras un login correcto. Vacía la caché: nada del usuario anterior debe sobrevivir. */
export function startSession(token: string, expiresInSeconds: number, email: string) {
  const claims = decodeJwtPayload(token)
  current = {
    token,
    expiresAt: Date.now() + expiresInSeconds * 1000,
    userId: typeof claims.sub === 'string' ? claims.sub : '',
    email,
    roles: normalizeRoles(claims.role),
  }
  queryClient.clear()
  emit()
}

/** Logout o token rechazado/caducado. Vacía la caché (PC compartido: el siguiente no ve nada del anterior). */
export function endSession() {
  if (!current) return
  current = null
  queryClient.clear()
  emit()
}

/**
 * Token para la cabecera Authorization, o null si no hay sesión.
 * Comprueba la caducidad al usarlo (sin temporizadores: un setTimeout se desfasa si la
 * pestaña se suspende o el equipo se duerme). Si ya caducó, cierra la sesión.
 */
export function getValidToken(): string | null {
  if (!current) return null
  if (Date.now() >= current.expiresAt) {
    endSession()
    return null
  }
  return current.token
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

/** Sesión actual para componentes; se re-renderizan al iniciar o cerrar sesión. */
export function useSession(): Session | null {
  return useSyncExternalStore(subscribe, () => current)
}

export function hasRole(session: Session | null, role: string): boolean {
  return session?.roles.includes(role) ?? false
}

/** Página de inicio según el rol: el Dashboard es solo de Admin, un Customer empieza en sus envíos. */
export function homeFor(session: Session | null): string {
  return hasRole(session, Roles.Admin) ? '/' : '/envios'
}

/**
 * Lee el payload del JWT (la parte central). Va en Base64URL: codificado, NO cifrado, por eso
 * el front puede leerlo. No se verifica la firma aquí: eso solo lo puede hacer quien tiene la clave (la API).
 */
function decodeJwtPayload(token: string): Record<string, unknown> {
  try {
    const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=')
    const bytes = Uint8Array.from(atob(padded), (c) => c.charCodeAt(0))
    return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>
  } catch {
    return {}
  }
}

/** El claim "role" llega como string si hay un rol y como array si hay varios. */
function normalizeRoles(role: unknown): string[] {
  if (typeof role === 'string') return [role]
  if (Array.isArray(role)) return role.filter((r): r is string => typeof r === 'string')
  return []
}
