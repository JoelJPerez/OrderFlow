import { useTheme } from '@mui/material/styles'
import { BarChart } from '@mui/x-charts/BarChart'
import { formatMoney, formatNumber } from '../../lib/format'
import { useGetSalesReportQuery } from './analyticsApi'
import { chartLocaleText } from './chartLocale'
import { periodLabel, tickEvery } from './range'
import ReportCard from './ReportCard'
import type { Granularity, RangeArgs } from './types'

const subtitle: Record<Granularity, string> = {
  Day: 'por día',
  Week: 'por semana (desde el lunes)',
  Month: 'por mes',
}

/** Ingresos por período; los períodos sin ventas vienen en cero desde la API. */
export default function SalesCard({ range, granularity }: { range: RangeArgs; granularity: Granularity }) {
  const theme = useTheme()
  const { data, error, isFetching, refetch } = useGetSalesReportQuery({ ...range, granularity })
  const periods = data?.periods ?? []

  return (
    <ReportCard
      title="Ventas"
      subheader={`Pedidos confirmados, despachados y entregados, ${subtitle[granularity]}`}
      error={error}
      onRetry={refetch}
    >
      <BarChart
        height={300}
        loading={isFetching && !data}
        dataset={periods.map((p) => ({
          period: periodLabel(p.periodStart, granularity),
          revenue: p.revenue,
          orders: p.orders,
        }))}
        xAxis={[{ scaleType: 'band', dataKey: 'period', tickLabelInterval: tickEvery(periods.length) }]}
        yAxis={[{ width: 72, valueFormatter: (value: number) => formatMoney(value).replace(/\.00$/, '') }]}
        series={[
          {
            dataKey: 'revenue',
            label: 'Ingresos',
            color: theme.palette.primary.main,
            valueFormatter: (value, { dataIndex }) =>
              `${formatMoney(value ?? 0)} · ${formatNumber(periods[dataIndex]?.orders ?? 0)} pedidos`,
          },
        ]}
        grid={{ horizontal: true }}
        hideLegend
        localeText={chartLocaleText}
      />
    </ReportCard>
  )
}
