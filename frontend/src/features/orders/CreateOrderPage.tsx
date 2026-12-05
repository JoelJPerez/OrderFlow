import { zodResolver } from '@hookform/resolvers/zod'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/DeleteOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CardHeader from '@mui/material/CardHeader'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { enqueueSnackbar } from 'notistack'
import { Controller, useFieldArray, useForm, useWatch, type FieldPath } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import FormErrorAlert from '../../components/FormErrorAlert'
import FormTextField from '../../components/FormTextField'
import PageHeader from '../../components/PageHeader'
import { formatMoney, formatNumber } from '../../lib/format'
import { useServerErrors } from '../../lib/useServerErrors'
import { useCreateOrderMutation } from './ordersApi'
import ProductPicker from './ProductPicker'
import { createOrderSchema, type CreateOrderValues } from './schemas'

const MAX_LINES = 50

// Rutas de error de la API → campos del formulario. "lines" (p. ej. producto repetido) no
// tiene campo propio y va a la alerta general.
const mapField = (path: string): FieldPath<CreateOrderValues> | null => {
  if (path === 'customerName' || path === 'customerEmail') return path
  const line = /^lines\.(\d+)\.(productId|quantity)$/.exec(path)
  if (!line) return null
  return line[2] === 'productId' ? `lines.${Number(line[1])}.product` : `lines.${Number(line[1])}.quantity`
}

export default function CreateOrderPage() {
  const navigate = useNavigate()
  const [createOrder] = useCreateOrderMutation()
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm({
    resolver: zodResolver(createOrderSchema),
    defaultValues: {
      customerName: '',
      customerEmail: '',
      lines: [{ product: null, quantity: '1' }],
    } satisfies CreateOrderValues,
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'lines' })
  const { formError, handleServerError } = useServerErrors(setError, mapField)

  // Total en vivo con los precios actuales; el total oficial lo calcula la API al crear
  const lines = useWatch({ control, name: 'lines' })
  const selectedIds = lines.flatMap((line) => (line.product ? [line.product.id] : []))
  const lineTotals = lines.map((line) => (line.product ? line.product.unitPrice * (Number(line.quantity) || 0) : 0))
  const total = lineTotals.reduce((sum, value) => sum + value, 0)

  const onSubmit = handleSubmit(async (values) => {
    const result = await createOrder({
      customerName: values.customerName,
      customerEmail: values.customerEmail || null,
      lines: values.lines.flatMap((line) => (line.product ? [{ productId: line.product.id, quantity: line.quantity }] : [])),
    })

    if ('error' in result && result.error) {
      handleServerError(result.error)
      return
    }

    enqueueSnackbar(`Pedido ${result.data.orderNumber} creado en borrador: el stock quedó reservado.`, {
      variant: 'success',
    })
    navigate(`/orders/${result.data.id}`)
  })

  return (
    <Box component="form" onSubmit={onSubmit} noValidate>
      <PageHeader title="Nuevo pedido" back={{ to: '/orders', label: 'Pedidos' }} />

      <Stack spacing={2}>
        <FormErrorAlert error={formError} />

        <Card>
          <CardHeader title="Cliente" slotProps={{ title: { variant: 'h6' } }} />
          <CardContent sx={{ pt: 0, display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
            <FormTextField control={control} name="customerName" label="Empresa cliente" autoFocus />
            <FormTextField control={control} name="customerEmail" label="Email de contacto (opcional)" type="email" />
          </CardContent>
        </Card>

        <Card>
          <CardHeader
            title="Líneas"
            subheader="Cada producto se reserva al crear el pedido; solo se ofrecen productos activos con stock."
            slotProps={{ title: { variant: 'h6' } }}
          />
          <CardContent sx={{ pt: 0 }}>
            <Stack spacing={2}>
              {fields.map((field, index) => {
                const line = lines[index]
                const product = line?.product ?? null
                const quantity = Number(line?.quantity) || 0
                const overAvailable = product !== null && quantity > product.quantityAvailable

                return (
                  <Box
                    key={field.id}
                    sx={{
                      display: 'grid',
                      gap: 2,
                      alignItems: 'start',
                      gridTemplateColumns: { xs: '1fr', md: 'minmax(0, 1fr) 150px 130px 40px' },
                    }}
                  >
                    <Controller
                      control={control}
                      name={`lines.${index}.product`}
                      render={({ field: productField, fieldState }) => (
                        <ProductPicker
                          value={productField.value}
                          onChange={productField.onChange}
                          excludeIds={selectedIds.filter((id) => id !== productField.value?.id)}
                          error={fieldState.error?.message}
                        />
                      )}
                    />
                    <FormTextField
                      control={control}
                      name={`lines.${index}.quantity`}
                      label="Cantidad"
                      type="number"
                      slotProps={{ htmlInput: { min: 1, step: 1 } }}
                      helperText={
                        overAvailable
                          ? `Supera lo disponible (${formatNumber(product.quantityAvailable)})`
                          : product
                            ? `Disponible: ${formatNumber(product.quantityAvailable)}`
                            : ' '
                      }
                    />
                    <Box sx={{ pt: 1, textAlign: { md: 'right' } }}>
                      <Typography variant="caption" color="text.secondary">
                        Subtotal
                      </Typography>
                      <Typography sx={{ fontWeight: 600 }}>{formatMoney(lineTotals[index] ?? 0)}</Typography>
                    </Box>
                    <Tooltip title="Quitar línea">
                      <span>
                        <IconButton
                          aria-label="Quitar línea"
                          onClick={() => remove(index)}
                          disabled={fields.length === 1}
                          sx={{ mt: 1 }}
                        >
                          <DeleteIcon />
                        </IconButton>
                      </span>
                    </Tooltip>
                  </Box>
                )
              })}

              <Box>
                <Button
                  startIcon={<AddIcon />}
                  onClick={() => append({ product: null, quantity: '1' })}
                  disabled={fields.length >= MAX_LINES}
                >
                  Agregar línea
                </Button>
              </Box>
            </Stack>
          </CardContent>
        </Card>

        <Card>
          <CardContent
            sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 2 }}
          >
            <Alert severity="info" sx={{ flex: '1 1 320px' }}>
              El pedido queda en borrador con el stock reservado. Después se confirma, se despacha y se entrega desde
              su detalle.
            </Alert>
            <Box sx={{ textAlign: 'right' }}>
              <Typography variant="body2" color="text.secondary">
                Total estimado
              </Typography>
              <Typography variant="h5" component="p">
                {formatMoney(total)}
              </Typography>
            </Box>
            <Box sx={{ display: 'flex', gap: 1 }}>
              <Button component={Link} to="/orders" disabled={isSubmitting}>
                Cancelar
              </Button>
              <Button type="submit" variant="contained" size="large" loading={isSubmitting}>
                Crear pedido
              </Button>
            </Box>
          </CardContent>
        </Card>
      </Stack>
    </Box>
  )
}
