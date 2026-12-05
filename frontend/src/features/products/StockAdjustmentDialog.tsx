import { zodResolver } from '@hookform/resolvers/zod'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { enqueueSnackbar } from 'notistack'
import { Controller, useForm, useWatch } from 'react-hook-form'
import FormErrorAlert from '../../components/FormErrorAlert'
import FormTextField from '../../components/FormTextField'
import { formatNumber } from '../../lib/format'
import { useServerErrors } from '../../lib/useServerErrors'
import { useAdjustStockMutation } from './productsApi'
import { stockAdjustmentSchema, type StockAdjustmentValues } from './schemas'
import type { Product } from './types'

interface Props {
  open: boolean
  product: Product
  onClose: () => void
}

// El error 400 de la API llega como quantityChange; en el formulario es la cantidad
const mapField = (path: string) => (path === 'quantityChange' ? ('quantity' as const) : null)

/** Entrada de mercancía o merma (Admin y Operator). La regla de no bajar de lo reservado es del dominio. */
export default function StockAdjustmentDialog({ open, product, onClose }: Props) {
  const [adjustStock] = useAdjustStockMutation()
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm({
    resolver: zodResolver(stockAdjustmentSchema),
    defaultValues: { direction: 'in', quantity: '' } satisfies StockAdjustmentValues,
  })
  const { formError, handleServerError } = useServerErrors(setError, mapField)

  // Vista previa del efecto del ajuste mientras se escribe
  const direction = useWatch({ control, name: 'direction' })
  const quantityText = useWatch({ control, name: 'quantity' })
  const quantity = Math.max(0, Math.trunc(Number(quantityText) || 0))
  const change = direction === 'in' ? quantity : -quantity
  const newOnHand = product.quantityOnHand + change
  const belowReserved = newOnHand < product.quantityReserved

  const onSubmit = handleSubmit(async (values) => {
    const quantityChange = values.direction === 'in' ? values.quantity : -values.quantity
    const result = await adjustStock({ id: product.id, quantityChange })

    if ('error' in result && result.error) {
      handleServerError(result.error)
      return
    }

    enqueueSnackbar(`Stock de ${product.sku} ajustado: ${formatNumber(result.data.quantityOnHand)} en bodega.`, {
      variant: 'success',
    })
    onClose()
  })

  return (
    <Dialog open={open} onClose={isSubmitting ? undefined : onClose} fullWidth maxWidth="xs">
      <Box component="form" onSubmit={onSubmit} noValidate>
        <DialogTitle>Ajustar stock</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography variant="body2" color="text.secondary">
              <Box component="span" sx={{ fontFamily: 'monospace' }}>
                {product.sku}
              </Box>{' '}
              · {product.name}
            </Typography>
            <FormErrorAlert error={formError} />
            <Controller
              control={control}
              name="direction"
              render={({ field }) => (
                <ToggleButtonGroup
                  exclusive
                  fullWidth
                  color="primary"
                  value={field.value}
                  onChange={(_event, value: 'in' | 'out' | null) => value && field.onChange(value)}
                >
                  <ToggleButton value="in">Entrada de mercancía</ToggleButton>
                  <ToggleButton value="out">Merma o salida</ToggleButton>
                </ToggleButtonGroup>
              )}
            />
            <FormTextField
              control={control}
              name="quantity"
              label="Cantidad"
              type="number"
              autoFocus
              slotProps={{ htmlInput: { min: 1, step: 1 } }}
            />
            <Box sx={{ display: 'grid', gridTemplateColumns: '1fr auto', rowGap: 0.5, fontSize: 14 }}>
              <span>En bodega</span>
              <strong>
                {formatNumber(product.quantityOnHand)} → {formatNumber(newOnHand)}
              </strong>
              <span>Reservado para pedidos abiertos</span>
              <strong>{formatNumber(product.quantityReserved)}</strong>
              <span>Disponible</span>
              <strong>
                {formatNumber(product.quantityAvailable)} → {formatNumber(newOnHand - product.quantityReserved)}
              </strong>
            </Box>
            {belowReserved && (
              <Alert severity="warning">
                En bodega no puede quedar menos de lo reservado ({formatNumber(product.quantityReserved)}): la API
                rechazará este ajuste.
              </Alert>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="submit" variant="contained" loading={isSubmitting}>
            Aplicar ajuste
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
