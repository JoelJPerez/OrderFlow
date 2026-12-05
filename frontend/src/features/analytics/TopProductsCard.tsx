import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import { useTheme } from '@mui/material/styles'
import { BarChart } from '@mui/x-charts/BarChart'
import { formatMoney, formatNumber } from '../../lib/format'
import { useGetTopProductsQuery } from './analyticsApi'
import { chartLocaleText } from './chartLocale'
import ReportCard from './ReportCard'
import type { RangeArgs, TopProductsSort } from './types'

const LIMIT = 10

const shorten = (text: string) => (text.length > 26 ? `${text.slice(0, 25)}…` : text)

interface Props {
  range: RangeArgs
  sortBy: TopProductsSort
  onSortChange: (sortBy: TopProductsSort) => void
}

/** Los 10 productos más vendidos, por ingresos o por unidades. */
export default function TopProductsCard({ range, sortBy, onSortChange }: Props) {
  const theme = useTheme()
  const { data, error, isFetching, refetch } = useGetTopProductsQuery({ ...range, sortBy, limit: LIMIT })
  const items = data?.items ?? []
  const byRevenue = sortBy === 'Revenue'

  return (
    <ReportCard
      title="Top productos"
      subheader={
        data
          ? `${formatMoney(data.totalRevenue)} y ${formatNumber(data.totalUnits)} unidades vendidas en el rango`
          : 'Ingresos y unidades vendidas'
      }
      action={
        <ToggleButtonGroup
          size="small"
          exclusive
          value={sortBy}
          onChange={(_event, value: TopProductsSort | null) => value && onSortChange(value)}
          aria-label="Ordenar productos por"
        >
          <ToggleButton value="Revenue">Ingresos</ToggleButton>
          <ToggleButton value="Units">Unidades</ToggleButton>
        </ToggleButtonGroup>
      }
      error={error}
      onRetry={refetch}
    >
      <BarChart
        height={Math.max(220, items.length * 34 + 48)}
        layout="horizontal"
        loading={isFetching && !data}
        dataset={items.map((p) => ({ name: shorten(p.name), value: byRevenue ? p.revenue : p.units }))}
        yAxis={[{ scaleType: 'band', dataKey: 'name', width: 190 }]}
        xAxis={[
          {
            valueFormatter: (value: number) =>
              byRevenue ? formatMoney(value).replace(/\.00$/, '') : formatNumber(value),
          },
        ]}
        series={[
          {
            dataKey: 'value',
            label: byRevenue ? 'Ingresos' : 'Unidades',
            color: theme.palette.secondary.main,
            valueFormatter: (value, { dataIndex }) => {
              const product = items[dataIndex]
              if (!product) return ''
              return byRevenue
                ? `${formatMoney(value ?? 0)} (${product.revenueShare} %) · ${formatNumber(product.units)} u.`
                : `${formatNumber(value ?? 0)} u. · ${formatMoney(product.revenue)}`
            },
          },
        ]}
        grid={{ vertical: true }}
        hideLegend
        localeText={{ ...chartLocaleText, noData: 'Sin ventas en el período' }}
      />
    </ReportCard>
  )
}
