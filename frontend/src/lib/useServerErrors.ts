import type { SerializedError } from '@reduxjs/toolkit'
import type { FetchBaseQueryError } from '@reduxjs/toolkit/query'
import { useCallback, useState } from 'react'
import type { FieldPath, FieldValues, UseFormSetError } from 'react-hook-form'
import { toApiError } from '../api/problemDetails'

export interface FormError {
  message: string
  /** Errores 400 que no corresponden a ningún campo del formulario. */
  details: string[]
}

/**
 * Reparte el error de una mutación entre el formulario y una alerta general:
 * - 400: cada error va a su campo (setError); los que no tienen campo, a la alerta.
 * - 409, 422 y el resto: el mensaje del servidor (ProblemDetails.title) va a la alerta.
 *
 * mapField traduce la ruta del error de la API a un campo del formulario, o null si no existe.
 */
export function useServerErrors<TValues extends FieldValues>(
  setError: UseFormSetError<TValues>,
  mapField: (path: string) => FieldPath<TValues> | null,
) {
  const [formError, setFormError] = useState<FormError | null>(null)

  const handleServerError = useCallback(
    (error: FetchBaseQueryError | SerializedError) => {
      const apiError = toApiError(error)
      const details: string[] = []
      let placedInFields = false

      for (const [path, message] of Object.entries(apiError.fieldErrors)) {
        const field = mapField(path)
        if (field) {
          setError(field, { type: 'server', message })
          placedInFields = true
        } else {
          details.push(message)
        }
      }

      // Un 400 cuyos errores quedaron todos en sus campos no necesita alerta general
      setFormError(apiError.status === 400 && placedInFields && details.length === 0
        ? null
        : { message: apiError.message, details })
    },
    [mapField, setError],
  )

  const clearFormError = useCallback(() => setFormError(null), [])

  return { formError, handleServerError, clearFormError }
}
