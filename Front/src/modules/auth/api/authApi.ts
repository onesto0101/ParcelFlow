import { http } from '@/shared/api/http'

/** Respuesta de POST /api/auth/login (LoginResult en Users.Application). */
export interface LoginResponse {
  accessToken: string
  tokenType: 'Bearer'
  /** Segundos de vida del token (900 = 15 min). */
  expiresIn: number
}

export const authApi = {
  login: (email: string, password: string) =>
    http<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),
}
