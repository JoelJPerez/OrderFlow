import { zodResolver } from '@hookform/resolvers/zod'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import FormControlLabel from '@mui/material/FormControlLabel'
import InputAdornment from '@mui/material/InputAdornment'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import { enqueueSnackbar } from 'notistack'
import { Controller, useForm, type FieldPath } from 'react-hook-form'
import FormErrorAlert from '../../components/FormErrorAlert'
import FormTextField from '../../components/FormTextField'
import { useServerErrors } from '../../lib/useServerErrors'
import { useCreateProductMutation, useUpdateProductMutation } from './productsApi'
import { productSchema, type ProductFormValues } from './schemas'
import type { Product } from './types'

interface Props {
  open: boolean
  /** null = crear un producto nuevo. */
  product: Product | null
  onClose: () => void
}

const formFields: readonly string[] = ['sku', 'name', 'description', 'unitPrice', 'initialStock', 'reorderPoint']

// Las claves de los errores 400 de la API coinciden con los campos del formulario
const mapField = (path: string) => (formFields.includes(path) ? (path as FieldPath<ProductFormValues>) : null)

const toFormValues = (product: Product | null): ProductFormValues =>
  product
    ? {
        sku: product.sku,
        name: product.name,
        description: product.description ?? '',
        unitPrice: String(product.unitPrice),
        initialStock: '0',
        reorderPoint: String(product.reorderPoint),
        isActive: product.isActive,
      }
    : { sku: '', name: '', description: '', unitPrice: '', initialStock: '0', reorderPoint: '0', isActive: true }

/** Alta y edición de productos (solo Admin). El stock se cambia con ajustes, no aquí. */
export default function ProductFormDialog({ open, product, onClose }: Props) {
  const [createProduct] = useCreateProductMutation()
  const [updateProduct] = useUpdateProductMutation()
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm({ resolver: zodResolver(productSchema), defaultValues: toFormValues(product) })
  const { formError, handleServerError } = useServerErrors(setError, mapField)

  const onSubmit = handleSubmit(async (values) => {
    const description = values.description || null
    const result = product
      ? await updateProduct({
          id: product.id,
          name: values.name,
          description,
          unitPrice: values.unitPrice,
          isActive: values.isActive,
          reorderPoint: values.reorderPoint,
        })
      : await createProduct({
          sku: values.sku,
          name: values.name,
          description,
          unitPrice: values.unitPrice,
          initialStock: values.initialStock,
          reorderPoint: values.reorderPoint,
        })

    if ('error' in result && result.error) {
      handleServerError(result.error)
      return
    }

    enqueueSnackbar(product ? `Producto ${values.sku} actualizado.` : `Producto ${values.sku} creado.`, {
      variant: 'success',
    })
    onClose()
  })

  return (
    <Dialog open={open} onClose={isSubmitting ? undefined : onClose} fullWidth maxWidth="sm">
      <Box component="form" onSubmit={onSubmit} noValidate>
        <DialogTitle>{product ? 'Editar producto' : 'Nuevo producto'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <FormErrorAlert error={formError} />
            <FormTextField
              control={control}
              name="sku"
              label="SKU"
              disabled={product !== null}
              helperText={product ? 'El SKU no se puede cambiar.' : 'Letras, números, guiones y guiones bajos.'}
              autoFocus={!product}
            />
            <FormTextField control={control} name="name" label="Nombre" autoFocus={product !== null} />
            <FormTextField control={control} name="description" label="Descripción (opcional)" multiline minRows={2} />
            <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: product ? '1fr 1fr' : '1fr 1fr 1fr' } }}>
              <FormTextField
                control={control}
                name="unitPrice"
                label="Precio unitario"
                type="number"
                slotProps={{
                  input: { startAdornment: <InputAdornment position="start">$</InputAdornment> },
                  htmlInput: { min: 0, step: '0.01', inputMode: 'decimal' },
                }}
              />
              {!product && (
                <FormTextField
                  control={control}
                  name="initialStock"
                  label="Stock inicial"
                  type="number"
                  slotProps={{ htmlInput: { min: 0, step: 1 } }}
                />
              )}
              <FormTextField
                control={control}
                name="reorderPoint"
                label="Punto de reorden"
                type="number"
                helperText="Alerta de stock bajo"
                slotProps={{ htmlInput: { min: 0, step: 1 } }}
              />
            </Box>
            {product && (
              <Controller
                control={control}
                name="isActive"
                render={({ field }) => (
                  <FormControlLabel
                    control={<Switch checked={field.value} onChange={(event) => field.onChange(event.target.checked)} />}
                    label="Activo: se puede vender en pedidos nuevos"
                  />
                )}
              />
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="submit" variant="contained" loading={isSubmitting}>
            {product ? 'Guardar cambios' : 'Crear producto'}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
