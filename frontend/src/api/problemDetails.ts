import type { SerializedError } from '@reduxjs/toolkit'
import type { FetchBaseQueryError } from '@reduxjs/toolkit/query'

/** Error de la API normalizado para la UI. */
export interface ApiError {
  /** Código HTTP, o null si no hubo respuesta (API caída, CORS, red). */
  status: number | null
  /** Mensaje para el usuario: el título del ProblemDetails o uno genérico en español. */
  message: string
  /** Errores 400 por campo, con la ruta del campo del formulario (lines.0.quantity). */
  fieldErrors: Record<string, string>
}

/** Cuerpo RFC 7807 que devuelve el ExceptionHandlingMiddleware de la API. */
interface ProblemDetails {
  title?: string
  status?: number
  errors?: Record<string, string[]>
}

// Respaldo para respuestas sin cuerpo (401 y 403 los responde el middleware de autenticación)
const fallbackMessages: Record<number, string> = {
  400: 'Revisa los datos ingresados.',
  401: 'Tu sesión expiró. Inicia sesión de nuevo.',
  403: 'No tienes permisos para realizar esta acción.',
  404: 'El recurso no existe o fue eliminado.',
  409: 'Los datos cambiaron mientras trabajabas. Recarga e intenta de nuevo.',
  422: 'La operación no está permitida en el estado actual.',
}

/**
 * Convierte la clave de un error de validación en la ruta del campo del formulario:
 * "CustomerName" → "customerName", "Lines[0].Quantity" → "lines.0.quantity" y
 * "$.lines[0].quantity" (errores de deserialización de ASP.NET) → "lines.0.quantity".
 */
export function toFieldPath(key: string): string {
  return key
    .replace(/^\$\.?/, '')
    .replace(/\[(\d+)\]/g, '.$1')
    .split('.')
    .filter(Boolean)
    .map((segment) => segment.charAt(0).toLowerCase() + segment.slice(1))
    .join('.')
}

export function toApiError(error: FetchBaseQueryError | SerializedError | undefined): ApiError {
  if (error && 'status' in error) {
    if (typeof error.status === 'number') {
      const problem = (error.data ?? {}) as ProblemDetails
      const fieldErrors: Record<string, string> = {}

      for (const [key, messages] of Object.entries(problem.errors ?? {})) {
        if (messages.length > 0) fieldErrors[toFieldPath(key)] = messages.join(' ')
      }

      return {
        status: error.status,
        message:
          problem.title ??
          fallbackMessages[error.status] ??
          (error.status >= 500 ? 'Ocurrió un error interno en el servidor.' : `Error ${error.status}.`),
        fieldErrors,
      }
    }

    if (error.status === 'FETCH_ERROR') {
      return {
        status: null,
        message: 'No se pudo conectar con la API. Verifica que esté en ejecución.',
        fieldErrors: {},
      }
    }
  }

  return { status: null, message: 'Ocurrió un error inesperado.', fieldErrors: {} }
}
