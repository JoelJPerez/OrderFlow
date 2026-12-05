import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import { useTheme } from '@mui/material/styles'
import { BarChart } from '@mui/x-charts/BarChart'
import { formatHours, formatNumber } from '../../lib/format'
import { useGetFulfillmentReportQuery } from './analyticsApi'
import { chartLocaleText } from './chartLocale'
import { periodLabel, tickEvery } from './range'
import ReportCard from './ReportCard'
import type { Granularity, RangeArgs } from './types'

const hours = (value: number | null) => (value === null ? '—' : formatHours(value))

/**
 * Pedidos entregados en el rango: horas promedio de cada etapa por período (barras apiladas)
 * y distribución del lead time total.
 */
export default function FulfillmentCard({ range, granularity }: { range: RangeArgs; granularity: Granularity }) {
  const theme = useTheme()
  const { data, error, isFetching, refetch } = useGetFulfillmentReportQuery({ ...range, granularity })
  const periods = data?.periods ?? []
  const loading = isFetching && !data

  return (
    <ReportCard
      title="Fulfillment"
      subheader={
        data
          ? `${formatNumber(data.deliveredOrders)} pedidos entregados · lead time P50 ${hours(data.p50LeadTimeHours)}, P90 ${hours(data.p90LeadTimeHours)}`
          : 'Pedidos entregados en el rango'
      }
      error={error}
      onRetry={refetch}
    >
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '3fr 2fr' } }}>
        <Box>
          <Typography variant="subtitle2" color="text.secondary">
            Horas promedio por etapa
          </Typography>
          <BarChart
            height={280}
            loading={loading}
            dataset={periods.map((p) => ({
              period: periodLabel(p.periodStart, granularity),
              confirm: p.averages.hoursToConfirm,
              ship: p.averages.hoursToShip,
              transit: p.averages.hoursInTransit,
            }))}
            xAxis={[{ scaleType: 'band', dataKey: 'period', tickLabelInterval: tickEvery(periods.length) }]}
            yAxis={[{ width: 48, valueFormatter: (value: number) => `${value} h` }]}
            series={[
              { dataKey: 'confirm', label: 'Confirmación', stack: 'total', color: theme.palette.info.main, valueFormatter: hours },
              { dataKey: 'ship', label: 'Preparación', stack: 'total', color: theme.palette.primary.main, valueFormatter: hours },
              { dataKey: 'transit', label: 'Tránsito', stack: 'total', color: theme.palette.success.main, valueFormatter: hours },
            ]}
            grid={{ horizontal: true }}
            localeText={{ ...chartLocaleText, noData: 'Sin entregas en el período' }}
          />
        </Box>
        <Box>
          <Typography variant="subtitle2" color="text.secondary">
            Lead time total (creación → entrega)
          </Typography>
          <BarChart
            height={280}
            loading={loading}
            dataset={(data?.distribution ?? []).map((b) => ({ label: b.label, orders: b.orders }))}
            xAxis={[{ scaleType: 'band', dataKey: 'label' }]}
            yAxis={[{ width: 40, tickMinStep: 1 }]}
            series={[
              {
                dataKey: 'orders',
                label: 'Pedidos',
                color: theme.palette.warning.main,
                valueFormatter: (value) => `${formatNumber(value ?? 0)} pedidos`,
              },
            ]}
            grid={{ horizontal: true }}
            hideLegend
            localeText={{ ...chartLocaleText, noData: 'Sin entregas en el período' }}
          />
        </Box>
      </Box>
    </ReportCard>
  )
}
