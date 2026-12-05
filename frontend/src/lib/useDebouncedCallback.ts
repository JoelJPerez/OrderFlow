import { useCallback, useEffect, useRef } from 'react'

/**
 * Devuelve una versión de callback que se ejecuta cuando dejan de llegar llamadas durante
 * `delay` ms. Sirve para buscar mientras se escribe sin una petición por tecla.
 */
export function useDebouncedCallback<TArgs extends unknown[]>(callback: (...args: TArgs) => void, delay: number) {
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined)
  const latest = useRef(callback)

  useEffect(() => {
    latest.current = callback
  }, [callback])

  // Al desmontar se cancela la llamada pendiente
  useEffect(() => () => clearTimeout(timer.current), [])

  return useCallback(
    (...args: TArgs) => {
      clearTimeout(timer.current)
      timer.current = setTimeout(() => latest.current(...args), delay)
    },
    [delay],
  )
}
