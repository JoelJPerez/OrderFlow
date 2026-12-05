import InventoryIcon from '@mui/icons-material/Inventory2Outlined'
import LocalShippingIcon from '@mui/icons-material/LocalShippingOutlined'
import PaymentsIcon from '@mui/icons-material/PaymentsOutlined'
import ReceiptIcon from '@mui/icons-material/ReceiptLongOutlined'
import RefreshIcon from '@mui/icons-material/Refresh'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CardHeader from '@mui/material/CardHeader'
import { Link } from 'react-router'
import { toApiError } from '../../api/problemDetails'
import LoadingScreen from '../../components/LoadingScreen'
import PageHeader from '../../components/PageHeader'
import StatusScreen from '../../components/StatusScreen'
import dayjs from '../../lib/dayjs'
import { formatMoney, formatNumber, formatPercent } from '../../lib/format'
import { useCurrentUser } from '../auth/useAuth'
import DailySalesChart from './DailySalesChart'
import { useGetDashboardQuery } from './dashboardApi'
import KpiCard from './KpiCard'
import LowStockTable from './LowStockTable'
import OrdersByStatus from './OrdersByStatus'
import type { SalesSummary } from './types'

const monthName = (summary: SalesSummary) => dayjs(summary.monthStart).format('MMMM')

export default function DashboardPage() {
  const user = useCurrentUser()
  // Al volver al dashboard se refresca: otros usuarios del tenant pueden haber cambiado datos
  const { data, error, isLoading, isFetching, refetch } = useGetDashboardQuery(undefined, {
    refetchOnMountOrArgChange: true,
  })

  if (isLoading) return <LoadingScreen message="Calculando indicadores…" />
  if (!data) {
    return (
      <StatusScreen
        title="No se pudo cargar el dashboard"
        message={toApiError(error).message}
        action={
          <Button variant="contained" onClick={() => refetch()}>
            Reintentar
          </Button>
        }
      />
    )
  }

  const { currentMonth, previousMonth } = data
  const count = (status: string) => data.ordersByStatus.find((s) => s.status === status)?.orderCount ?? 0
  const salesChange = previousMonth.amount > 0 ? currentMonth.amount / previousMonth.amount - 1 : null
  const month = dayjs(currentMonth.monthStart).format('MMMM YYYY')

  return (
    <>
      <PageHeader
        title="Dashboard"
        subtitle={`${user?.tenantName} · ${month.charAt(0).toUpperCase()}${month.slice(1)} (UTC)`}
        actions={
          <Button startIcon={<RefreshIcon />} onClick={() => refetch()} loading={isFetching} loadingPosition="start">
            Actualizar
          </Button>
        }
      />

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(4, 1fr)' } }}>
        <KpiCard
          title="Ventas del mes"
          value={formatMoney(currentMonth.amount)}
          icon={<PaymentsIcon fontSize="small" />}
          caption={
            salesChange === null ? (
              `${formatNumber(currentMonth.orderCount)} pedidos · sin ventas en ${monthName(previousMonth)}`
            ) : (
              <Box
                component="span"
                sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, color: salesChange >= 0 ? 'success.main' : 'error.main' }}
              >
                {salesChange >= 0 ? <TrendingUpIcon fontSize="small" /> : <TrendingDownIcon fontSize="small" />}
                {formatPercent(salesChange)} vs {monthName(previousMonth)}
              </Box>
            )
          }
        />
        <KpiCard
          title="Ticket promedio"
          value={formatMoney(currentMonth.averageOrderValue)}
          icon={<ReceiptIcon fontSize="small" />}
          caption={`${formatNumber(currentMonth.orderCount)} ventas · ${monthName(previousMonth)}: ${formatMoney(previousMonth.averageOrderValue)}`}
        />
        <KpiCard
          title="Por despachar"
          value={formatNumber(count('Confirmed'))}
          icon={<LocalShippingIcon fontSize="small" />}
          caption={`Pedidos confirmados · ${formatNumber(count('Draft'))} en borrador`}
          to="/orders?status=Confirmed"
        />
        <KpiCard
          title="Stock bajo"
          value={formatNumber(data.lowStockCount)}
          icon={<InventoryIcon fontSize="small" />}
          caption="Productos en o bajo su punto de reorden"
          to="/products?lowStock=true"
          tone={data.lowStockCount > 0 ? 'warning' : 'primary'}
        />
      </Box>

      <Box sx={{ display: 'grid', gap: 2, mt: 2, gridTemplateColumns: { xs: '1fr', lg: '3fr 2fr' } }}>
        <Card>
          <CardHeader
            title="Ventas de los últimos 30 días"
            subheader="Pedidos confirmados, despachados y entregados"
            slotProps={{ title: { variant: 'h6' } }}
          />
          <CardContent sx={{ pt: 0 }}>
            <DailySalesChart data={data.dailySales} />
          </CardContent>
        </Card>
        <Card>
          <CardHeader title="Pedidos por estado" subheader="Histórico del tenant" slotProps={{ title: { variant: 'h6' } }} />
          <CardContent sx={{ pt: 0 }}>
            <OrdersByStatus data={data.ordersByStatus} />
          </CardContent>
        </Card>
      </Box>

      <Card sx={{ mt: 2 }}>
        <CardHeader
          title="Productos con stock bajo"
          subheader="Disponible en o bajo el punto de reorden; primero los más críticos"
          slotProps={{ title: { variant: 'h6' } }}
          action={
            data.lowStockCount > 0 && (
              <Button component={Link} to="/products?lowStock=true">
                Ver todos ({formatNumber(data.lowStockCount)})
              </Button>
            )
          }
        />
        <LowStockTable products={data.lowStockProducts} />
      </Card>
    </>
  )
}
