import { AdapterDayjs } from '@mui/x-date-pickers/AdapterDayjs'
import { DatePicker } from '@mui/x-date-pickers/DatePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { esES } from '@mui/x-date-pickers/locales'
import type { Dayjs } from 'dayjs'
import { useMemo } from 'react'
import dayjs from '../../lib/dayjs'

const localeText = esES.components.MuiLocalizationProvider.defaultProps.localeText
const URL_FORMAT = 'YYYY-MM-DD'

interface Props {
  from: string | null
  to: string | null
  onChange: (changes: { from?: string | null; to?: string | null }) => void
}

/** Rango de fechas con dos DatePicker. Los valores viven en la URL como "YYYY-MM-DD". */
export default function OrderDateFilters({ from, to, onChange }: Props) {
  // Memo: el picker no debe recibir un objeto nuevo en cada render mientras se escribe
  const fromValue = useMemo(() => (from ? dayjs(from) : null), [from])
  const toValue = useMemo(() => (to ? dayjs(to) : null), [to])

  // Mientras se escribe a mano llegan fechas incompletas: solo se aplican las válidas o el borrado
  const handle = (key: 'from' | 'to') => (value: Dayjs | null) => {
    if (value === null) onChange({ [key]: null })
    else if (value.isValid()) onChange({ [key]: value.format(URL_FORMAT) })
  }

  const slotProps = {
    textField: { size: 'small' as const, fullWidth: false, sx: { width: 180 } },
    field: { clearable: true },
  }

  return (
    <LocalizationProvider dateAdapter={AdapterDayjs} adapterLocale="es" localeText={localeText}>
      <DatePicker
        label="Desde"
        value={fromValue}
        onChange={handle('from')}
        maxDate={toValue ?? undefined}
        slotProps={slotProps}
      />
      <DatePicker label="Hasta" value={toValue} onChange={handle('to')} minDate={fromValue ?? undefined} slotProps={slotProps} />
    </LocalizationProvider>
  )
}
