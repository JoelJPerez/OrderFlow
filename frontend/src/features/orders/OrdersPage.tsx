import AddIcon from '@mui/icons-material/Add'
import SearchIcon from '@mui/icons-material/Search'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import InputAdornment from '@mui/material/InputAdornment'
import MuiLink from '@mui/material/Link'
import MenuItem from '@mui/material/MenuItem'
import TextField from '@mui/material/TextField'
import type { GridColDef } from '@mui/x-data-grid'
import { useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { toApiError } from '../../api/problemDetails'
import { PAGE_SIZE_OPTIONS } from '../../api/types'
import AppDataGrid from '../../components/AppDataGrid'
import DateRangeFilter from '../../components/DateRangeFilter'
import FormErrorAlert from '../../components/FormErrorAlert'
import PageHeader from '../../components/PageHeader'
import { formatDateTime, formatMoney } from '../../lib/format'
import { useDebouncedCallback } from '../../lib/useDebouncedCallback'
import { readPositiveInt, useUrlParams } from '../../lib/useUrlParams'
import { useCan } from '../auth/useAuth'
import OrderStatusChip from './OrderStatusChip'
import { isOrderStatus, ORDER_STATUSES, orderStatusLabel } from './orderStatus'
import { useGetOrdersQuery } from './ordersApi'
import type { OrderSummary } from './types'

export default function OrdersPage() {
  const can = useCan()
  const navigate = useNavigate()
  const [params, setParams] = useUrlParams()
  const statusParam = params.get('status')
  const status = isOrderStatus(statusParam) ? statusParam : undefined
  const search = params.get('search') ?? ''
  const from = params.get('from')
  const to = params.get('to')
  const page = readPositiveInt(params, 'page', 1)
  const pageSize = readPositiveInt(params, 'pageSize', 20)

  const [searchText, setSearchText] = useState(search)
  const applySearch = useDebouncedCallback((value: string) => setParams({ search: value.trim(), page: null }), 350)

  const { data, error, isFetching } = useGetOrdersQuery({
    status,
    search: search || undefined,
    from: from ?? undefined,
    to: to ?? undefined,
    page,
    pageSize,
  })

  const hasFilters = Boolean(status || search || from || to)

  const columns = useMemo<GridColDef<OrderSummary>[]>(
    () => [
      {
        field: 'orderNumber',
        headerName: 'Número',
        width: 140,
        renderCell: ({ row }) => (
          <MuiLink
            component={Link}
            to={`/orders/${row.id}`}
            onClick={(event) => event.stopPropagation()}
            sx={{ fontFamily: 'monospace', fontWeight: 600 }}
            underline="hover"
          >
            {row.orderNumber}
          </MuiLink>
        ),
      },
      { field: 'customerName', headerName: 'Cliente', flex: 1, minWidth: 220 },
      {
        field: 'status',
        headerName: 'Estado',
        width: 140,
        renderCell: ({ row }) => <OrderStatusChip status={row.status} />,
      },
      { field: 'itemCount', headerName: 'Líneas', type: 'number', width: 90 },
      {
        field: 'total',
        headerName: 'Total',
        type: 'number',
        width: 130,
        valueFormatter: (value: number) => formatMoney(value),
      },
      {
        field: 'createdAt',
        headerName: 'Creado',
        width: 190,
        valueFormatter: (value: string) => formatDateTime(value),
      },
    ],
    [],
  )

  const apiError = error ? toApiError(error) : null

  return (
    <>
      <PageHeader
        title="Pedidos"
        subtitle="Las fechas filtran por día de creación en UTC."
        actions={
          can('manageOrders') && (
            <Button variant="contained" startIcon={<AddIcon />} component={Link} to="/orders/new">
              Nuevo pedido
            </Button>
          )
        }
      />

      <Card sx={{ p: 2, mb: 2, display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 2 }}>
        <TextField
          size="small"
          label="Buscar por número o cliente"
          value={searchText}
          onChange={(event) => {
            setSearchText(event.target.value)
            applySearch(event.target.value)
          }}
          fullWidth={false}
          sx={{ width: 280 }}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon fontSize="small" />
                </InputAdornment>
              ),
            },
          }}
        />
        <TextField
          select
          size="small"
          label="Estado"
          value={status ?? ''}
          onChange={(event) => setParams({ status: event.target.value || null, page: null })}
          fullWidth={false}
          sx={{ width: 180 }}
          slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
        >
          <MenuItem value="">Todos</MenuItem>
          {ORDER_STATUSES.map((s) => (
            <MenuItem key={s} value={s}>
              {orderStatusLabel[s]}
            </MenuItem>
          ))}
        </TextField>
        <DateRangeFilter from={from} to={to} onChange={(changes) => setParams({ ...changes, page: null })} />
        {hasFilters && (
          <Button
            onClick={() => {
              setSearchText('')
              setParams({ status: null, search: null, from: null, to: null, page: null })
            }}
          >
            Limpiar filtros
          </Button>
        )}
      </Card>

      {apiError && (
        <Box sx={{ mb: 2 }}>
          <FormErrorAlert error={{ message: apiError.message, details: Object.values(apiError.fieldErrors) }} />
        </Box>
      )}

      <AppDataGrid
        rows={data?.items ?? []}
        columns={columns}
        rowCount={data?.totalCount ?? 0}
        loading={isFetching}
        paginationMode="server"
        paginationModel={{ page: page - 1, pageSize }}
        onPaginationModelChange={(model) => setParams({ page: model.page + 1, pageSize: model.pageSize })}
        pageSizeOptions={PAGE_SIZE_OPTIONS}
        onRowClick={({ row }) => navigate(`/orders/${row.id}`)}
        sx={{ '& .MuiDataGrid-row': { cursor: 'pointer' } }}
      />
    </>
  )
}
