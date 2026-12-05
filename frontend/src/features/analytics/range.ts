import dayjs from '../../lib/dayjs'
import type { Granularity } from './types'

const URL_FORMAT = 'YYYY-MM-DD'
const DEFAULT_DAYS = 90

export type RangePreset = '30d' | '90d' | '12m'

export const RANGE_PRESETS: { value: RangePreset; label: string }[] = [
  { value: '30d', label: '30 días' },
  { value: '90d', label: '90 días' },
  { value: '12m', label: '12 meses' },
]

export const GRANULARITIES: { value: Granularity; label: string }[] = [
  { value: 'Day', label: 'Día' },
  { value: 'Week', label: 'Semana' },
  { value: 'Month', label: 'Mes' },
]

/** Hoy como día UTC: los reportes agrupan por días UTC, igual que la API. */
export const utcToday = () => new Date().toISOString().slice(0, 10)

/** Mismos defaults que la API: sin fechas, los últimos 90 días hasta hoy. */
export function resolveRange(from: string | null, to: string | null) {
  const today = utcToday()
  const end = to ?? (from && dayjs(from).add(DEFAULT_DAYS - 1, 'day').format(URL_FORMAT) < today
    ? dayjs(from).add(DEFAULT_DAYS - 1, 'day').format(URL_FORMAT)
    : today)
  const start = from ?? dayjs(end).subtract(DEFAULT_DAYS - 1, 'day').format(URL_FORMAT)
  return { from: start, to: end, days: dayjs(end).diff(dayjs(start), 'day') + 1 }
}

/** Fechas de un atajo; el de 90 días es el default, así que deja la URL limpia. */
export function presetRange(preset: RangePreset): { from: string | null; to: string | null } {
  const today = utcToday()
  switch (preset) {
    case '30d':
      return { from: dayjs(today).subtract(29, 'day').format(URL_FORMAT), to: today }
    case '12m':
      return { from: dayjs(today).subtract(1, 'year').add(1, 'day').format(URL_FORMAT), to: today }
    default:
      return { from: null, to: null }
  }
}

export function activePreset(from: string | null, to: string | null): RangePreset | null {
  return RANGE_PRESETS.map((p) => p.value).find((preset) => {
    const range = presetRange(preset)
    return range.from === from && range.to === to
  }) ?? null
}

/** Sin granularidad en la URL se elige una que deje una serie legible. */
export const autoGranularity = (days: number): Granularity => (days <= 31 ? 'Day' : days <= 180 ? 'Week' : 'Month')

export const isGranularity = (value: string | null): value is Granularity =>
  GRANULARITIES.some((g) => g.value === value)

/** Etiqueta del eje: día y semana por su fecha de inicio, mes por su nombre. */
export const periodLabel = (periodStart: string, granularity: Granularity) =>
  dayjs(periodStart).format(granularity === 'Month' ? 'MMM YY' : 'D MMM')

/** Muestra como mucho unas 12 etiquetas en el eje x para que no se encimen. */
export const tickEvery = (count: number) => {
  const step = Math.max(1, Math.ceil(count / 12))
  return (_value: unknown, index: number) => index % step === 0
}
