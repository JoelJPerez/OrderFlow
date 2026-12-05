import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CardHeader from '@mui/material/CardHeader'
import Step from '@mui/material/Step'
import StepLabel from '@mui/material/StepLabel'
import Stepper from '@mui/material/Stepper'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { enqueueSnackbar } from 'notistack'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { toApiError } from '../../api/problemDetails'
import ConfirmDialog from '../../components/ConfirmDialog'
import LoadingScreen from '../../components/LoadingScreen'
import PageHeader from '../../components/PageHeader'
import StatusScreen from '../../components/StatusScreen'
import { formatDateTime, formatMoney, formatNumber } from '../../lib/format'
import { useCan } from '../auth/useAuth'
import CancelOrderDialog from './CancelOrderDialog'
import OrderStatusChip from './OrderStatusChip'
import { transitionActions, type OrderAction } from './orderStatus'
import { useChangeOrderStatusMutation, useGetOrderQuery } from './ordersApi'
import type { Order } from './types'

const successMessage: Record<Exclude<OrderAction, 'cancel'>, string> = {
  confirm: 'confirmado',
  ship: 'despachado: el stock reservado salió de bodega',
  deliver: 'marcado como entregado',
}

/** Pasos del ciclo de vida con su fecha; un pedido cancelado termina en el paso de cancelación. */
function lifecycleSteps(order: Order) {
  const steps = [
    { label: 'Creado (borrador)', at: order.createdAt as string | null },
    { label: 'Confirmado', at: order.confirmedAt },
    { label: 'Despachado', at: order.shippedAt },
    { label: 'Entregado', at: order.deliveredAt },
  ]
  if (order.status !== 'Cancelled') return { steps, error: false }

  const reached = steps.filter((step) => step.at !== null)
  return { steps: [...reached, { label: 'Cancelado', at: order.cancelledAt }], error: true }
}

export default function OrderDetailPage() {
  const { id = '' } = useParams()
  const can = useCan()
  const { data: order, error, isLoading } = useGetOrderQuery(id, { skip: !id })
  const [changeStatus, { isLoading: isChanging }] = useChangeOrderStatusMutation()
  const [shipOpen, setShipOpen] = useState(false)
  const [shipError, setShipError] = useState<string | null>(null)
  const [cancelDialog, setCancelDialog] = useState({ open: false, key: 0 })

  if (isLoading) return <LoadingScreen message="Cargando pedido…" />
  if (!order) {
    const apiError = toApiError(error)
    return (
      <StatusScreen
        title={apiError.status === 404 ? 'Pedido no encontrado' : 'No se pudo cargar el pedido'}
        message={apiError.status === 404 ? 'No existe o pertenece a otra empresa.' : apiError.message}
        action={
          <Button component={Link} to="/orders" variant="contained">
            Volver a pedidos
          </Button>
        }
      />
    )
  }

  const run = async (action: Exclude<OrderAction, 'cancel'>) => {
    const result = await changeStatus({ id: order.id, action })
    if ('error' in result && result.error) {
      // 422 (transición inválida, p. ej. otro usuario lo cambió antes) o 409: mensaje del servidor
      const message = toApiError(result.error).message
      if (action === 'ship') setShipError(message)
      else enqueueSnackbar(message, { variant: 'error' })
      return
    }
    setShipOpen(false)
    enqueueSnackbar(`Pedido ${order.orderNumber} ${successMessage[action]}.`, { variant: 'success' })
  }

  const onTransition = (action: OrderAction) => {
    if (action === 'cancel') setCancelDialog((d) => ({ open: true, key: d.key + 1 }))
    else if (action === 'ship') {
      setShipError(null)
      setShipOpen(true)
    } else void run(action)
  }

  // Los botones salen de allowedTransitions (la API) y solo para quien puede gestionar pedidos
  const actions = can('manageOrders')
    ? order.allowedTransitions.flatMap((target) => {
        const transition = transitionActions[target]
        return transition ? [transition] : []
      })
    : []

  const { steps, error: cancelled } = lifecycleSteps(order)
  const activeStep = cancelled ? steps.length - 1 : steps.filter((step) => step.at !== null).length

  return (
    <>
      <PageHeader
        back={{ to: '/orders', label: 'Pedidos' }}
        title={
          <Box component="span" sx={{ display: 'inline-flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
            Pedido {order.orderNumber}
            <OrderStatusChip status={order.status} size="medium" />
          </Box>
        }
        subtitle={`Creado el ${formatDateTime(order.createdAt)}${order.createdByName ? ` por ${order.createdByName}` : ''}`}
        actions={actions.map((transition) => (
          <Button
            key={transition.action}
            variant={transition.action === 'cancel' ? 'outlined' : 'contained'}
            color={transition.color}
            onClick={() => onTransition(transition.action)}
            disabled={isChanging}
          >
            {transition.label}
          </Button>
        ))}
      />

      {!can('manageOrders') && order.allowedTransitions.length > 0 && (
        <Alert severity="info" sx={{ mb: 2 }}>
          Solo lectura: tu rol no puede cambiar el estado de los pedidos.
        </Alert>
      )}

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', lg: '2fr 1fr' }, alignItems: 'start' }}>
        <Card>
          <CardHeader title="Líneas" slotProps={{ title: { variant: 'h6' } }} />
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>SKU</TableCell>
                  <TableCell>Producto</TableCell>
                  <TableCell align="right">Cantidad</TableCell>
                  <TableCell align="right">Precio unitario</TableCell>
                  <TableCell align="right">Total</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {order.items.map((item) => (
                  <TableRow key={item.productId}>
                    <TableCell sx={{ fontFamily: 'monospace' }}>{item.sku}</TableCell>
                    <TableCell>{item.productName}</TableCell>
                    <TableCell align="right">{formatNumber(item.quantity)}</TableCell>
                    <TableCell align="right">{formatMoney(item.unitPrice)}</TableCell>
                    <TableCell align="right">{formatMoney(item.lineTotal)}</TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell colSpan={4} align="right" sx={{ fontWeight: 700, borderBottom: 0 }}>
                    Total del pedido
                  </TableCell>
                  <TableCell align="right" sx={{ fontWeight: 700, borderBottom: 0 }}>
                    {formatMoney(order.total)}
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </TableContainer>
        </Card>

        <Box sx={{ display: 'grid', gap: 2 }}>
          <Card>
            <CardHeader title="Cliente" slotProps={{ title: { variant: 'h6' } }} />
            <CardContent sx={{ pt: 0 }}>
              <Typography sx={{ fontWeight: 600 }}>{order.customerName}</Typography>
              <Typography variant="body2" color="text.secondary">
                {order.customerEmail ?? 'Sin email de contacto'}
              </Typography>
            </CardContent>
          </Card>

          <Card>
            <CardHeader title="Ciclo de vida" slotProps={{ title: { variant: 'h6' } }} />
            <CardContent sx={{ pt: 0 }}>
              <Stepper orientation="vertical" activeStep={activeStep}>
                {steps.map((step, index) => (
                  <Step key={step.label} completed={step.at !== null && !(cancelled && index === steps.length - 1)}>
                    <StepLabel
                      error={cancelled && index === steps.length - 1}
                      optional={
                        <Typography variant="caption" color="text.secondary">
                          {step.at ? formatDateTime(step.at) : 'Pendiente'}
                        </Typography>
                      }
                    >
                      {step.label}
                    </StepLabel>
                  </Step>
                ))}
              </Stepper>
              {order.cancellationReason && (
                <Alert severity="error" sx={{ mt: 2 }}>
                  Motivo: {order.cancellationReason}
                </Alert>
              )}
            </CardContent>
          </Card>
        </Box>
      </Box>

      <ConfirmDialog
        open={shipOpen}
        title={`Despachar ${order.orderNumber}`}
        message="Las unidades reservadas salen físicamente de bodega. Un pedido despachado ya no se puede cancelar."
        confirmLabel="Despachar"
        loading={isChanging}
        error={shipError}
        onConfirm={() => void run('ship')}
        onClose={() => setShipOpen(false)}
      />
      <CancelOrderDialog
        key={cancelDialog.key}
        open={cancelDialog.open}
        order={order}
        onClose={() => setCancelDialog((d) => ({ ...d, open: false }))}
      />
    </>
  )
}
