// Formatos en un solo lugar. La API no define moneda: se muestran dólares.
const LOCALE = 'es-MX'

const money = new Intl.NumberFormat(LOCALE, {
  style: 'currency',
  currency: 'USD',
  currencyDisplay: 'narrowSymbol',
})
const integer = new Intl.NumberFormat(LOCALE)
const percent = new Intl.NumberFormat(LOCALE, {
  style: 'percent',
  maximumFractionDigits: 1,
  signDisplay: 'exceptZero',
})
const date = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium' })
const dateTime = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium', timeStyle: 'short' })

export const formatMoney = (value: number) => money.format(value)

export const formatNumber = (value: number) => integer.format(value)

/** 0.296 → "+29.6 %" */
export const formatPercent = (ratio: number) => percent.format(ratio)

/** Fecha y hora ISO de la API (UTC) en la hora local del navegador. */
export const formatDateTime = (iso: string) => dateTime.format(new Date(iso))

export const formatDate = (iso: string) => date.format(new Date(iso))

/** Fecha sin hora (DateOnly, "2026-12-04"): se interpreta como día calendario, sin zona horaria. */
export const formatDay = (day: string) => {
  const [year, month, dayOfMonth] = day.split('-').map(Number)
  return date.format(new Date(year, month - 1, dayOfMonth))
}
