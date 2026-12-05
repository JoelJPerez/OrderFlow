import { numberText } from '../../lib/formFields'
import { z } from '../../lib/zod'
import type { Product } from '../products/types'

// Mismas reglas que CreateOrderCommandValidator. La disponibilidad no se bloquea aquí: puede
// cambiar en cualquier momento y la decide la API al reservar (422 si no alcanza).
export const createOrderSchema = z.object({
  customerName: z.string().trim().min(1, 'Ingresa el nombre del cliente.').max(200, 'Máximo 200 caracteres.'),
  customerEmail: z.union([z.literal(''), z.email('Ingresa un email válido.').max(320, 'Máximo 320 caracteres.')]),
  lines: z
    .array(
      z.object({
        product: z
          .custom<Product | null>((value) => value === null || typeof value === 'object')
          .refine((product) => product !== null, { message: 'Elige un producto.' }),
        quantity: numberText({ min: 1, max: 10_000, integer: true }),
      }),
    )
    .min(1, 'Agrega al menos una línea.')
    .max(50, 'Un pedido admite como máximo 50 líneas.'),
})

export type CreateOrderValues = z.input<typeof createOrderSchema>

export const cancelOrderSchema = z.object({
  reason: z.string().trim().max(500, 'Máximo 500 caracteres.'),
})
