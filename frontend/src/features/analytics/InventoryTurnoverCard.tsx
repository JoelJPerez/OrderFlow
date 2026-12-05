import Box from '@mui/material/Box'
import { useTheme } from '@mui/material/styles'
import type { GridColDef } from '@mui/x-data-grid'
import { BarChart } from '@mui/x-charts/BarChart'
import AppDataGrid from '../../components/AppDataGrid'
import { formatDecimal, formatNumber } from '../../lib/format'
import { useGetInventoryTurnoverQuery } from './analyticsApi'
import { chartLocaleText } from './chartLocale'
import ReportCard from './ReportCard'
import type { InventoryTurnoverItem, RangeArgs } from './types'

const CHART_ITEMS = 8
const optional = (value: number | null) => (value === null ? '—' : formatDecimal(value))

const columns: GridColDef<InventoryTurnoverItem>[] = [
  {
    field: 'sku',
    headerName: 'SKU',
    width: 150,
    renderCell: ({ value }) => (
      <Box component="span" sx={{ fontFamily: 'monospace' }}>
        {value}
      </Box>
    ),
  },
  { field: 'name', headerName: 'Producto', flex: 1, minWidth: 200 },
  { field: 'unitsShipped', headerName: 'Despachadas', type: 'number', width: 120, valueFormatter: formatNumber },
  { field: 'averageOnHand', headerName: 'Stock promedio', type: 'number', width: 135, valueFormatter: formatDecimal },
  { field: 'turnover', headerName: 'Rotación', type: 'number', width: 105, valueFormatter: optional },
  { field: 'closingStock', headerName: 'Stock al cierre', type: 'number', width: 130, valueFormatter: formatNumber },
  {
    field: 'daysOfCover',
    headerName: 'Días de cobertura',
    description: 'Días que dura el stock al cierre al ritmo de despacho del rango',
    type: 'number',
    width: 150,
    valueFormatter: (value: number | null) => (value === null ? 'Sin despachos' : formatDecimal(value)),
  },
]

/** Rotación por producto: despachos sobre el stock promedio exacto, calculado desde el kardex. */
export default function InventoryTurnoverCard({ range }: { range: RangeArgs }) {
  const theme = useTheme()
  const { data, error, isFetching, refetch } = useGetInventoryTurnoverQuery(range)
  const items = data?.items ?? []
  const top = items.filter((p) => p.turnover !== null && p.turnover > 0).slice(0, CHART_ITEMS)

  return (
    <ReportCard
      title="Rotación de inventario"
      subheader={
        data
          ? `Rotación total ${optional(data.turnover)} · ${formatNumber(data.unitsShipped)} unidades despachadas en ${formatNumber(data.days)} días`
          : 'Unidades despachadas sobre el stock promedio del rango'
      }
      error={error}
      onRetry={refetch}
    >
      <BarChart
        height={240}
        loading={isFetching && !data}
        dataset={top.map((p) => ({ sku: p.sku, turnover: p.turnover }))}
        xAxis={[{ scaleType: 'band', dataKey: 'sku' }]}
        yAxis={[{ width: 48 }]}
        series={[
          {
            dataKey: 'turnover',
            label: 'Rotación',
            color: theme.palette.secondary.main,
            valueFormatter: (value, { dataIndex }) =>
              `${optional(value)} veces · stock promedio ${formatDecimal(top[dataIndex]?.averageOnHand ?? 0)}`,
          },
        ]}
        grid={{ horizontal: true }}
        hideLegend
        localeText={{ ...chartLocaleText, noData: 'Sin despachos en el período' }}
      />
      <AppDataGrid
        rows={items}
        columns={columns}
        getRowId={(row) => row.productId}
        loading={isFetching && !data}
        density="compact"
        pageSizeOptions={[10, 25, 50]}
        initialState={{ pagination: { paginationModel: { pageSize: 10 } } }}
        sx={{ mt: 2 }}
      />
    </ReportCard>
  )
}
