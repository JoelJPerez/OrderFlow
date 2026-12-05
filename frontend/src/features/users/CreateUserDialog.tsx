import { zodResolver } from '@hookform/resolvers/zod'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import { enqueueSnackbar } from 'notistack'
import { useForm, useWatch, type FieldPath } from 'react-hook-form'
import FormErrorAlert from '../../components/FormErrorAlert'
import FormTextField from '../../components/FormTextField'
import { useServerErrors } from '../../lib/useServerErrors'
import { roleLabel } from '../auth/permissions'
import type { UserRole } from '../auth/types'
import { createUserSchema, type CreateUserValues } from './schemas'
import { useCreateUserMutation } from './usersApi'

const roleDescription: Record<UserRole, string> = {
  Admin: 'Todo: catálogo, inventario, pedidos y usuarios.',
  Operator: 'Crea y gestiona pedidos y ajusta stock.',
  Viewer: 'Consulta pedidos, productos y el dashboard.',
}

const formFields: readonly string[] = ['fullName', 'email', 'role', 'password']
const mapField = (path: string) => (formFields.includes(path) ? (path as FieldPath<CreateUserValues>) : null)

/** Alta de usuarios en el tenant del Admin (el tenant lo asigna la API desde el token). */
export default function CreateUserDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [createUser] = useCreateUserMutation()
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm({
    resolver: zodResolver(createUserSchema),
    defaultValues: { fullName: '', email: '', role: 'Operator', password: '' } satisfies CreateUserValues,
  })
  const { formError, handleServerError } = useServerErrors(setError, mapField)
  const role = useWatch({ control, name: 'role' })

  const onSubmit = handleSubmit(async (values) => {
    const result = await createUser(values)

    if ('error' in result && result.error) {
      handleServerError(result.error)
      return
    }

    enqueueSnackbar(`Usuario ${result.data.email} creado.`, { variant: 'success' })
    onClose()
  })

  return (
    <Dialog open={open} onClose={isSubmitting ? undefined : onClose} fullWidth maxWidth="sm">
      <Box component="form" onSubmit={onSubmit} noValidate>
        <DialogTitle>Nuevo usuario</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <FormErrorAlert error={formError} />
            <FormTextField control={control} name="fullName" label="Nombre completo" autoFocus />
            <FormTextField control={control} name="email" label="Email" type="email" autoComplete="off" />
            <FormTextField control={control} name="role" label="Rol" select helperText={roleDescription[role]}>
              {(Object.keys(roleLabel) as UserRole[]).map((value) => (
                <MenuItem key={value} value={value}>
                  {roleLabel[value]}
                </MenuItem>
              ))}
            </FormTextField>
            <FormTextField
              control={control}
              name="password"
              label="Contraseña inicial"
              type="password"
              autoComplete="new-password"
              helperText="Mínimo 8 caracteres."
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="submit" variant="contained" loading={isSubmitting}>
            Crear usuario
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
