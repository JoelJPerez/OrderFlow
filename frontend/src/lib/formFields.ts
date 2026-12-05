import { z } from './zod'

interface NumberOptions {
  min?: number
  max?: number
  integer?: boolean
  /** Máximo de decimales (p. ej. 2 para precios). */
  decimals?: number
}

/**
 * Campo numérico de formulario: el input trabaja con texto y zod lo valida y lo convierte a
 * número al enviar. Así un campo vacío da un mensaje claro en vez de NaN.
 */
export function numberText({ min, max, integer, decimals }: NumberOptions = {}) {
  let number = z.number({ error: 'Ingresa un número válido.' })
  if (integer) number = number.int('Debe ser un número entero.')
  if (min !== undefined) number = number.min(min, `Debe ser mayor o igual a ${min}.`)
  if (max !== undefined) number = number.max(max, `Debe ser menor o igual a ${max}.`)

  const checked =
    decimals === undefined
      ? number
      : number.refine((value) => Number.isInteger(Number((value * 10 ** decimals).toFixed(6))), {
          message: `Usa como máximo ${decimals} decimales.`,
        })

  return z.string().trim().min(1, 'Este campo es obligatorio.').transform(Number).pipe(checked)
}
