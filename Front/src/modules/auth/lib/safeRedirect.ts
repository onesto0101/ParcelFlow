/**
 * Ruta a la que volver tras el login, solo si es INTERNA. Evita una redirección abierta
 * (OWASP A01): "/login?redirect=https://sitio-malo.com" mandaría a la víctima, ya logueada,
 * fuera de la app. Aquí la ruta viene del state del router (no de la URL, nadie la puede
 * fabricar en un enlace), pero se valida igual: defensa en profundidad.
 *
 * "//sitio-malo.com" empieza por "/" pero el navegador lo trata como otro dominio, por eso se rechaza.
 */
export function safeRedirect(target: unknown): string | null {
  if (typeof target !== 'string') return null
  if (!target.startsWith('/') || target.startsWith('//') || target.startsWith('/\\')) return null
  if (target === '/login' || target.startsWith('/login?')) return null
  return target
}
