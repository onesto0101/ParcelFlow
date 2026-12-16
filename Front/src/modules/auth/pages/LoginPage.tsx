import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Navigate, useLocation, type Location } from 'react-router'
import { z } from 'zod'
import { CircleAlertIcon, LogInIcon, PackageIcon } from 'lucide-react'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { ApiError } from '@/shared/api/http'
import { homeFor, startSession, useSession, type Session } from '@/shared/auth/session'
import { FormField } from '@/shared/components/FormField'
import { authApi } from '../api/authApi'
import { safeRedirect } from '../lib/safeRedirect'

const loginSchema = z.object({
  email: z.email('Escribe un correo válido'),
  password: z.string().min(1, 'Escribe tu contraseña'),
})
type LoginForm = z.infer<typeof loginSchema>

/** Lo que RequireAuth deja en el state al mandarnos aquí: la página que se quería abrir. */
interface LoginState {
  from?: Location
}

/**
 * Página /login (pública, fuera de AppLayout: sin menú ni buscador).
 * Tras entrar, vuelve a la página que pedía el usuario o, si no hay, a la de inicio de su rol.
 */
export function LoginPage() {
  const session = useSession()
  const location = useLocation()
  const from = (location.state as LoginState | null)?.from

  const { register, handleSubmit, setError, formState } = useForm<LoginForm>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })
  const { errors, isSubmitting } = formState

  function destination(s: Session) {
    const target = from ? `${from.pathname}${from.search}${from.hash}` : null
    return safeRedirect(target) ?? homeFor(s)
  }

  async function onSubmit({ email, password }: LoginForm) {
    try {
      const result = await authApi.login(email, password)
      // Al guardar la sesión este componente se re-renderiza con session != null y el
      // <Navigate> de abajo lo lleva a su destino. No hace falta navegar a mano aquí.
      startSession(result.accessToken, result.expiresIn, email)
    } catch (error) {
      // 401 = credenciales incorrectas. Mismo mensaje para correo inexistente y contraseña mala:
      // la API tampoco distingue (no revela qué correos existen).
      const message =
        error instanceof ApiError && error.status === 401 ? 'Correo o contraseña incorrectos.' : (error as Error).message
      setError('root', { message })
    }
  }

  // Hay sesión (recién iniciada, o escribió /login a mano): fuera del formulario.
  // replace: el botón "atrás" no debe volver al login.
  if (session) return <Navigate to={destination(session)} replace />

  return (
    <div className="flex min-h-svh items-center justify-center bg-muted/30 px-4">
      <Card className="w-full max-w-sm">
        <CardHeader className="items-center text-center">
          <div className="mx-auto mb-2 flex size-11 items-center justify-center rounded-lg bg-primary text-primary-foreground">
            <PackageIcon className="size-6" />
          </div>
          <CardTitle className="text-xl">Iniciar sesión</CardTitle>
          <CardDescription>Accede a ParcelFlow con tu cuenta</CardDescription>
        </CardHeader>
        <CardContent>
          <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
            {errors.root && (
              <Alert variant="destructive">
                <CircleAlertIcon />
                <AlertDescription>{errors.root.message}</AlertDescription>
              </Alert>
            )}

            <FormField id="email" label="Correo" error={errors.email?.message}>
              <Input id="email" type="email" autoComplete="username" autoFocus aria-invalid={!!errors.email} {...register('email')} />
            </FormField>

            <FormField id="password" label="Contraseña" error={errors.password?.message}>
              <Input id="password" type="password" autoComplete="current-password" aria-invalid={!!errors.password} {...register('password')} />
            </FormField>

            <Button type="submit" className="w-full" disabled={isSubmitting}>
              <LogInIcon /> {isSubmitting ? 'Entrando…' : 'Entrar'}
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  )
}
