import PaymentsIcon from '@mui/icons-material/PaymentsOutlined'
import ReceiptIcon from '@mui/icons-material/ReceiptLongOutlined'
import RefreshIcon from '@mui/icons-material/Refresh'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCartOutlined'
import TimerIcon from '@mui/icons-material/TimerOutlined'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import { useAppDispatch } from '../../app/hooks'
import { baseApi } from '../../api/baseApi'
import DateRangeFilter from '../../components/DateRangeFilter'
import PageHeader from '../../components/PageHeader'
import { formatDay, formatHours, formatMoney, formatNumber, formatPercent } from '../../lib/format'
import { useUrlParams } from '../../lib/useUrlParams'
import { useCurrentUser } from '../auth/useAuth'
import KpiCard from '../dashboard/KpiCard'
import { useGetFulfillmentReportQuery, useGetSalesReportQuery } from './analyticsApi'
import FreshnessChip from './FreshnessChip'
import FulfillmentCard from './FulfillmentCard'
import InventoryTurnoverCard from './InventoryTurnoverCard'
import {
  activePreset,
  autoGranularity,
  GRANULARITIES,
  isGranularity,
  presetRange,
  RANGE_PRESETS,
  resolveRange,
  type RangePreset,
} from './range'
import SalesCard from './SalesCard'
import TopProductsCard from './TopProductsCard'
import type { Granularity, SalesTotals, TopProductsSort } from './types'

function Change({ current, previous, format }: { current: number; previous: number; format: (value: number) => string }) {
  if (previous <= 0) return <>Sin datos en el período anterior</>

  const change = current / previous - 1
  return (
    <Box
      component="span"
      sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, color: change >= 0 ? 'success.main' : 'error.main' }}
    >
      {change >= 0 ? <TrendingUpIcon fontSize="small" /> : <TrendingDownIcon fontSize="small" />}
      {formatPercent(change)} vs {format(previous)}
    </Box>
  )
}

export default function AnalyticsPage() {
  const user = useCurrentUser()
  const dispatch = useAppDispatch()
  const [params, setParams] = useUrlParams()

  // Filtros en la URL: from/to (días UTC), granularity y sortBy
  const fromParam = params.get('from')
  const toParam = params.get('to')
  const range = resolveRange(fromParam, toParam)
  const rangeArgs = { from: range.from, to: range.to }
  const granularityParam = params.get('granularity')
  const granularity: Granularity = isGranularity(granularityParam) ? granularityParam : autoGranularity(range.days)
  const sortBy: TopProductsSort = params.get('sortBy') === 'Units' ? 'Units' : 'Revenue'
  const preset = activePreset(fromParam, toParam)

  const sales = useGetSalesReportQuery({ ...rangeArgs, granularity })
  const fulfillment = useGetFulfillmentReportQuery({ ...rangeArgs, granularity })
  const totals: SalesTotals | undefined = sales.data?.totals
  const previous = sales.data?.previousTotals
  const refreshing = sales.isFetching || fulfillment.isFetching

  return (
    <>
      <PageHeader
        title="Analítica"
        subtitle={`${user?.tenantName} · ${formatDay(range.from)} – ${formatDay(range.to)} (UTC)`}
        actions={
          <>
            <FreshnessChip />
            <Button
              startIcon={<RefreshIcon />}
              onClick={() => dispatch(baseApi.util.invalidateTags(['Analytics']))}
              loading={refreshing}
              loadingPosition="start"
            >
              Actualizar
            </Button>
          </>
        }
      />

      <Card sx={{ p: 2, mb: 2, display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center' }}>
        <ToggleButtonGroup
          size="small"
          exclusive
          value={preset}
          onChange={(_event, value: RangePreset | null) => value && setParams({ ...presetRange(value), granularity: null })}
          aria-label="Rango rápido"
        >
          {RANGE_PRESETS.map((p) => (
            <ToggleButton key={p.value} value={p.value}>
              {p.label}
            </ToggleButton>
          ))}
        </ToggleButtonGroup>
        <DateRangeFilter from={fromParam} to={toParam} onChange={(changes) => setParams({ ...changes, granularity: null })} />
        <Box sx={{ flexGrow: 1 }} />
        <ToggleButtonGroup
          size="small"
          exclusive
          value={granularity}
          onChange={(_event, value: Granularity | null) => value && setParams({ granularity: value })}
          aria-label="Agrupar por"
        >
          {GRANULARITIES.map((g) => (
            <ToggleButton key={g.value} value={g.value}>
              {g.label}
            </ToggleButton>
          ))}
        </ToggleButtonGroup>
      </Card>

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(4, 1fr)' } }}>
        <KpiCard
          title="Ingresos"
          value={totals ? formatMoney(totals.revenue) : '—'}
          icon={<PaymentsIcon fontSize="small" />}
          caption={totals && previous && <Change current={totals.revenue} previous={previous.revenue} format={formatMoney} />}
        />
        <KpiCard
          title="Pedidos vendidos"
          value={totals ? formatNumber(totals.orders) : '—'}
          icon={<ShoppingCartIcon fontSize="small" />}
          caption={totals && `${formatNumber(totals.units)} unidades`}
        />
        <KpiCard
          title="Ticket promedio"
          value={totals ? formatMoney(totals.averageTicket) : '—'}
          icon={<ReceiptIcon fontSize="small" />}
          caption={
            totals && previous && <Change current={totals.averageTicket} previous={previous.averageTicket} format={formatMoney} />
          }
        />
        <KpiCard
          title="Lead time (P50)"
          value={fulfillment.data?.p50LeadTimeHours != null ? formatHours(fulfillment.data.p50LeadTimeHours) : '—'}
          icon={<TimerIcon fontSize="small" />}
          caption={
            fulfillment.data &&
            `P90 ${fulfillment.data.p90LeadTimeHours != null ? formatHours(fulfillment.data.p90LeadTimeHours) : '—'} · ${formatNumber(fulfillment.data.deliveredOrders)} entregados`
          }
        />
      </Box>

      <Box sx={{ display: 'grid', gap: 2, mt: 2, gridTemplateColumns: { xs: '1fr', lg: '3fr 2fr' } }}>
        <SalesCard range={rangeArgs} granularity={granularity} />
        <TopProductsCard range={rangeArgs} sortBy={sortBy} onSortChange={(value) => setParams({ sortBy: value === 'Units' ? value : null })} />
      </Box>

      <Box sx={{ mt: 2 }}>
        <FulfillmentCard range={rangeArgs} granularity={granularity} />
      </Box>

      <Box sx={{ mt: 2 }}>
        <InventoryTurnoverCard range={rangeArgs} />
      </Box>
    </>
  )
}
