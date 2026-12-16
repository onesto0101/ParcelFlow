import { QueryClient } from '@tanstack/react-query'

/**
 * Caché de datos del servidor (TanStack Query). Una sola instancia para toda la app.
 * Vive en su propio módulo (antes estaba en main.tsx) porque la sesión necesita vaciarla
 * al entrar o salir un usuario, y session.ts no puede importar main.tsx.
 */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: { staleTime: 30_000 }, // un dato se considera "fresco" 30 s: no se vuelve a pedir al navegar
  },
})
