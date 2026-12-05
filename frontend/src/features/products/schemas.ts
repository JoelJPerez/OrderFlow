import { numberText } from '../../lib/formFields'
import { z } from '../../lib/zod'

// Mismas reglas que los validadores del backend (CreateProduct/UpdateProduct): respuesta
// inmediata en el formulario. La API las vuelve a validar.
export const productSchema = z.object({
  sku: z
    .string()
    .trim()
    .min(1, 'Ingresa el SKU.')
    .max(64, 'Máximo 64 caracteres.')
    .regex(/^[A-Za-z0-9_-]+$/, 'Solo letras, números, guiones y guiones bajos.'),
  name: z.string().trim().min(1, 'Ingresa el nombre.').max(200, 'Máximo 200 caracteres.'),
  description: z.string().trim().max(1000, 'Máximo 1000 caracteres.'),
  unitPrice: numberText({ min: 0, max: 10_000_000, decimals: 2 }),
  initialStock: numberText({ min: 0, max: 10_000_000, integer: true }),
  reorderPoint: numberText({ min: 0, max: 1_000_000, integer: true }),
  isActive: z.boolean(),
})

export type ProductFormValues = z.input<typeof productSchema>

export const stockAdjustmentSchema = z.object({
  direction: z.enum(['in', 'out']),
  quantity: numberText({ min: 1, max: 100_000, integer: true }),
})

export type StockAdjustmentValues = z.input<typeof stockAdjustmentSchema>
