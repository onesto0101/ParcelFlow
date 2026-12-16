/**
 * Cliente HTTP mínimo sobre fetch. Todas las llamadas a la API pasan por aquí.
 *
 * Su trabajo principal: convertir las respuestas de error (ProblemDetails, el formato que
 * devuelve ExceptionToProblemDetailsHandler en el backend) en un ApiError tipado, para que
 * las pantallas puedan decidir qué hacer según `status`, `code` o `field`.
 * También es el único sitio que añade el token (Authorization: Bearer) y reacciona a un 401.
 */

import { endSession, getValidToken } from '@/shared/auth/session'

const API_URL = import.meta.env.VITE_API_URL

/** Forma del cuerpo de error que devuelve la API (RFC 9457 + nuestros campos extra). */
interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  code?: string
  field?: string
}

export class ApiError extends Error {
  readonly status: number
  /** Código estable del backend, ej. "shipment.not_found" o "validation.invalid". */
  readonly code?: string
  /** Campo del dominio que falló, ej. "Kilograms". */
  readonly field?: string

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `Error HTTP ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.code = problem.code
    this.field = problem.field
  }
}

export async function http<T>(path: string, init?: RequestInit): Promise<T> {
  // Token en memoria (null si no hay sesión o ya caducó; en ese caso getValidToken ya la cerró).
  const token = getValidToken()

  let response: Response
  try {
    response = await fetch(`${API_URL}${path}`, {
      ...init,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...init?.headers,
      },
    })
  } catch {
    // fetch solo lanza si no hubo respuesta: API apagada, sin red, o CORS bloqueado.
    throw new ApiError(0, {
      title: 'Sin conexión',
      detail: 'No se pudo contactar con la API. ¿Está arrancada en ' + API_URL + '?',
      code: 'network.unreachable',
    })
  }

  // 401 con token enviado = la API ya no acepta nuestra sesión (caducada, firma cambiada...).
  // Se cierra la sesión y las rutas protegidas (RequireAuth) mandan solas a /login.
  // Sin token enviado (login con contraseña mala, endpoint público) el 401 NO toca la sesión:
  // el error llega a la pantalla, que decide qué mostrar.
  // Un 403 tampoco: el usuario sí está autenticado, solo le falta permiso para ESA acción.
  if (response.status === 401 && token) endSession()

  if (!response.ok) {
    const problem = (await response.json().catch(() => ({}))) as ProblemDetails
    throw new ApiError(response.status, problem)
  }

  // 204 No Content (ej. cancelar) no trae cuerpo.
  if (response.status === 204) return undefined as T

  return (await response.json()) as T
}
