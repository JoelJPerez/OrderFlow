import { zodResolver } from '@hookform/resolvers/zod'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, type Location } from 'react-router'
import { useAppDispatch, useAppSelector } from '../../app/hooks'
import { toApiError } from '../../api/problemDetails'
import Brand from '../../components/Brand'
import FormTextField from '../../components/FormTextField'
import { z } from '../../lib/zod'
import { useLoginMutation } from './authApi'
import { loggedIn, selectSessionExpired, selectToken } from './authSlice'
import DemoAccounts from './DemoAccounts'

const schema = z.object({
  email: z.email('Ingresa un email válido.'),
  password: z.string().min(1, 'Ingresa tu contraseña.'),
})

type LoginValues = z.infer<typeof schema>

export default function LoginPage() {
  const dispatch = useAppDispatch()
  const location = useLocation()
  const token = useAppSelector(selectToken)
  const expired = useAppSelector(selectSessionExpired)
  const [login, { isLoading, error }] = useLoginMutation()
  const { control, handleSubmit, setValue } = useForm<LoginValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  })

  // Con sesión (recién iniciada o previa) se vuelve a la página que se quería abrir
  if (token) {
    const from = (location.state as { from?: Location } | null)?.from
    return <Navigate to={from ? `${from.pathname}${from.search}` : '/'} replace />
  }

  const onSubmit = handleSubmit(async (values) => {
    const result = await login(values)
    if ('data' in result && result.data) dispatch(loggedIn(result.data.token))
  })

  const pickDemoAccount = (email: string, password: string) => {
    setValue('email', email, { shouldValidate: true })
    setValue('password', password, { shouldValidate: true })
  }

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'grid',
        placeItems: 'center',
        p: 2,
        background: 'linear-gradient(135deg, #1d4ed8 0%, #0f766e 100%)',
      }}
    >
      <Card variant="elevation" elevation={8} sx={{ width: '100%', maxWidth: 440, p: { xs: 3, sm: 4 } }}>
        <Brand />
        <Typography variant="h5" component="h1" sx={{ mt: 3 }}>
          Iniciar sesión
        </Typography>
        <Typography color="text.secondary" sx={{ mb: 3 }}>
          Gestión de pedidos, inventario y catálogo de tu empresa.
        </Typography>

        <Box component="form" onSubmit={onSubmit} noValidate>
          <Stack spacing={2}>
            {error && <Alert severity="error">{toApiError(error).message}</Alert>}
            {expired && !error && <Alert severity="warning">Tu sesión expiró. Inicia sesión de nuevo.</Alert>}
            <FormTextField control={control} name="email" label="Email" type="email" autoComplete="username" autoFocus />
            <FormTextField
              control={control}
              name="password"
              label="Contraseña"
              type="password"
              autoComplete="current-password"
            />
            <Button type="submit" variant="contained" size="large" loading={isLoading}>
              Entrar
            </Button>
          </Stack>
        </Box>

        {import.meta.env.DEV && <DemoAccounts onPick={pickDemoAccount} />}
      </Card>
    </Box>
  )
}
