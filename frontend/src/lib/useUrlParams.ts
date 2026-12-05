import { useCallback } from 'react'
import { useSearchParams } from 'react-router'

type ParamValue = string | number | boolean | null | undefined

/**
 * Filtros y paginación en la URL (?status=Confirmed&page=2): se pueden compartir, sobreviven
 * a recargas y el botón Atrás funciona. Los valores vacíos, false o null quitan el parámetro.
 */
export function useUrlParams() {
  const [searchParams, setSearchParams] = useSearchParams()

  const setParams = useCallback(
    (changes: Record<string, ParamValue>) =>
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          for (const [key, value] of Object.entries(changes)) {
            if (value === null || value === undefined || value === '' || value === false) next.delete(key)
            else next.set(key, String(value))
          }
          return next
        },
        { replace: true },
      ),
    [setSearchParams],
  )

  return [searchParams, setParams] as const
}

/** Lee un entero positivo de la URL, con un valor por defecto si falta o es inválido. */
export function readPositiveInt(params: URLSearchParams, key: string, fallback: number) {
  const value = Number(params.get(key))
  return Number.isInteger(value) && value > 0 ? value : fallback
}
