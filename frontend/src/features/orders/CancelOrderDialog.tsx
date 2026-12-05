import { zodResolver } from '@hookform/resolvers/zod'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogContentText from '@mui/material/DialogContentText'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import { enqueueSnackbar } from 'notistack'
import { useForm } from 'react-hook-form'
import FormErrorAlert from '../../components/FormErrorAlert'
import FormTextField from '../../components/FormTextField'
import { useServerErrors } from '../../lib/useServerErrors'
import { useChangeOrderStatusMutation } from './ordersApi'
import { cancelOrderSchema } from './schemas'
import type { Order } from './types'

interface Props {
  open: boolean
  order: Order
  onClose: () => void
}

const mapField = (path: string) => (path === 'reason' ? ('reason' as const) : null)

export default function CancelOrderDialog({ open, order, onClose }: Props) {
  const [changeStatus] = useChangeOrderStatusMutation()
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm({ resolver: zodResolver(cancelOrderSchema), defaultValues: { reason: '' } })
  const { formError, handleServerError } = useServerErrors(setError, mapField)

  const onSubmit = handleSubmit(async ({ reason }) => {
    const result = await changeStatus({ id: order.id, action: 'cancel', reason })

    if ('error' in result && result.error) {
      handleServerError(result.error)
      return
    }

    enqueueSnackbar(`Pedido ${order.orderNumber} cancelado: el stock reservado volvió a estar disponible.`, {
      variant: 'success',
    })
    onClose()
  })

  return (
    <Dialog open={open} onClose={isSubmitting ? undefined : onClose} fullWidth maxWidth="sm">
      <Box component="form" onSubmit={onSubmit} noValidate>
        <DialogTitle>Cancelar pedido {order.orderNumber}</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <FormErrorAlert error={formError} />
            <DialogContentText>
              El stock reservado vuelve a estar disponible. Un pedido cancelado no se puede reactivar.
            </DialogContentText>
            <FormTextField
              control={control}
              name="reason"
              label="Motivo (opcional)"
              multiline
              minRows={2}
              autoFocus
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={isSubmitting}>
            Volver
          </Button>
          <Button type="submit" variant="contained" color="error" loading={isSubmitting}>
            Cancelar pedido
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
