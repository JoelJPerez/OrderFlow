import { useTheme } from '@mui/material/styles'
import { BarChart } from '@mui/x-charts/BarChart'
import dayjs from '../../lib/dayjs'
import { formatMoney } from '../../lib/format'
import type { DailySales } from './types'

/** Ventas diarias de los últimos 30 días (la API ya rellena con cero los días sin ventas). */
export default function DailySalesChart({ data }: { data: DailySales[] }) {
  const theme = useTheme()
  const dataset = data.map((d) => ({ day: dayjs(d.day).format('D MMM'), amount: d.amount, orders: d.orderCount }))

  return (
    <BarChart
      height={280}
      dataset={dataset}
      xAxis={[
        {
          scaleType: 'band',
          dataKey: 'day',
          // Una etiqueta cada 5 días para que no se encimen
          tickLabelInterval: (_value, index) => index % 5 === 0,
        },
      ]}
      yAxis={[{ width: 64, valueFormatter: (value: number) => formatMoney(value).replace(/\.00$/, '') }]}
      series={[
        {
          dataKey: 'amount',
          label: 'Ventas',
          color: theme.palette.primary.main,
          valueFormatter: (value) => formatMoney(value ?? 0),
        },
      ]}
      grid={{ horizontal: true }}
      hideLegend
      localeText={{ noData: 'Sin ventas en el periodo' }}
    />
  )
}
