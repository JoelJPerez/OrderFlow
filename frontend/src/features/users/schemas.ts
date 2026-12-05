import { z } from '../../lib/zod'

// Mismas reglas que CreateUserCommandValidator
export const createUserSchema = z.object({
  fullName: z.string().trim().min(1, 'Ingresa el nombre.').max(200, 'Máximo 200 caracteres.'),
  email: z.email('Ingresa un email válido.').max(320, 'Máximo 320 caracteres.'),
  role: z.enum(['Admin', 'Operator', 'Viewer']),
  password: z.string().min(8, 'La contraseña debe tener al menos 8 caracteres.'),
})

export type CreateUserValues = z.input<typeof createUserSchema>
