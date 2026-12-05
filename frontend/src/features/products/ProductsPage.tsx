import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/EditOutlined'
import SearchIcon from '@mui/icons-material/Search'
import TuneIcon from '@mui/icons-material/Tune'
import WarningIcon from '@mui/icons-material/WarningAmberRounded'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import Chip from '@mui/material/Chip'
import FormControlLabel from '@mui/material/FormControlLabel'
import InputAdornment from '@mui/material/InputAdornment'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import Tooltip from '@mui/material/Tooltip'
import { GridActionsCellItem, type GridColDef } from '@mui/x-data-grid'
import { enqueueSnackbar } from 'notistack'
import { useMemo, useState } from 'react'
import { toApiError } from '../../api/problemDetails'
import { PAGE_SIZE_OPTIONS } from '../../api/types'
import AppDataGrid from '../../components/AppDataGrid'
import ConfirmDialog from '../../components/ConfirmDialog'
import PageHeader from '../../components/PageHeader'
import { formatMoney, formatNumber } from '../../lib/format'
import { useDebouncedCallback } from '../../lib/useDebouncedCallback'
import { readPositiveInt, useUrlParams } from '../../lib/useUrlParams'
import { useCan } from '../auth/useAuth'
import ProductFormDialog from './ProductFormDialog'
import { useDeleteProductMutation, useGetProductsQuery } from './productsApi'
import StockAdjustmentDialog from './StockAdjustmentDialog'
import type { Product } from './types'

// El key cambia en cada apertura: el formulario arranca limpio y el contenido sigue montado
// mientras el diálogo se cierra con su animación.
interface DialogState {
  open: boolean
  product: Product | null
  key: number
}

const closedDialog: DialogState = { open: false, product: null, key: 0 }

export default function ProductsPage() {
  const can = useCan()
  const [params, setParams] = useUrlParams()
  const search = params.get('search') ?? ''
  const includeInactive = params.get('inactive') === 'true'
  const lowStockOnly = params.get('lowStock') === 'true'
  const page = readPositiveInt(params, 'page', 1)
  const pageSize = readPositiveInt(params, 'pageSize', 20)

  const [searchText, setSearchText] = useState(search)
  const applySearch = useDebouncedCallback((value: string) => setParams({ search: value.trim(), page: null }), 350)

  const { data, error, isFetching } = useGetProductsQuery({
    search: search || undefined,
    includeInactive: includeInactive || undefined,
    lowStockOnly: lowStockOnly || undefined,
    page,
    pageSize,
  })

  const [formDialog, setFormDialog] = useState(closedDialog)
  const [stockDialog, setStockDialog] = useState(closedDialog)
  const [deleting, setDeleting] = useState<Product | null>(null)
  const [deleteProduct, deletion] = useDeleteProductMutation()

  const canManageCatalog = can('manageCatalog')
  const canManageInventory = can('manageInventory')

  const columns = useMemo<GridColDef<Product>[]>(() => {
    const base: GridColDef<Product>[] = [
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
      {
        field: 'unitPrice',
        headerName: 'Precio',
        type: 'number',
        width: 110,
        valueFormatter: (value: number) => formatMoney(value),
      },
      {
        field: 'isActive',
        headerName: 'Estado',
        width: 100,
        renderCell: ({ value }) => (
          <Chip size="small" variant="outlined" label={value ? 'Activo' : 'Inactivo'} color={value ? 'success' : 'default'} />
        ),
      },
      { field: 'quantityOnHand', headerName: 'En bodega', type: 'number', width: 100 },
      { field: 'quantityReserved', headerName: 'Reservado', type: 'number', width: 100 },
      {
        field: 'quantityAvailable',
        headerName: 'Disponible',
        type: 'number',
        width: 120,
        renderCell: ({ row }) => (
          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 0.75, width: '100%' }}>
            {row.isLowStock && (
              <Tooltip title={`En o bajo el punto de reorden (${formatNumber(row.reorderPoint)})`}>
                <WarningIcon color="warning" fontSize="small" />
              </Tooltip>
            )}
            <span>{formatNumber(row.quantityAvailable)}</span>
          </Box>
        ),
      },
      { field: 'reorderPoint', headerName: 'Reorden', type: 'number', width: 90 },
    ]

    if (!canManageCatalog && !canManageInventory) return base

    return [
      ...base,
      {
        field: 'actions',
        type: 'actions',
        headerName: 'Acciones',
        width: 120,
        getActions: ({ row }) => [
          ...(canManageInventory
            ? [
                <GridActionsCellItem
                  key="stock"
                  icon={<TuneIcon />}
                  label="Ajustar stock"
                  onClick={() => setStockDialog((d) => ({ open: true, product: row, key: d.key + 1 }))}
                />,
              ]
            : []),
          ...(canManageCatalog
            ? [
                <GridActionsCellItem
                  key="edit"
                  icon={<EditIcon />}
                  label="Editar"
                  onClick={() => setFormDialog((d) => ({ open: true, product: row, key: d.key + 1 }))}
                />,
                <GridActionsCellItem key="delete" icon={<DeleteIcon />} label="Eliminar" onClick={() => setDeleting(row)} />,
              ]
            : []),
        ],
      },
    ]
  }, [canManageCatalog, canManageInventory])

  const confirmDelete = async () => {
    if (!deleting) return
    const result = await deleteProduct(deleting.id)
    if ('error' in result && result.error) return // el mensaje (p. ej. 422 por pedidos abiertos) queda en el diálogo

    enqueueSnackbar(`Producto ${deleting.sku} eliminado.`, { variant: 'success' })
    setDeleting(null)
  }

  const closeDelete = () => {
    setDeleting(null)
    deletion.reset()
  }

  return (
    <>
      <PageHeader
        title="Productos"
        subtitle="Catálogo e inventario. Disponible = en bodega − reservado para pedidos abiertos."
        actions={
          canManageCatalog && (
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              onClick={() => setFormDialog((d) => ({ open: true, product: null, key: d.key + 1 }))}
            >
              Nuevo producto
            </Button>
          )
        }
      />

      <Card sx={{ p: 2, mb: 2, display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 2 }}>
        <TextField
          size="small"
          label="Buscar por nombre o SKU"
          value={searchText}
          onChange={(event) => {
            setSearchText(event.target.value)
            applySearch(event.target.value)
          }}
          sx={{ maxWidth: 360 }}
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
        <FormControlLabel
          control={
            <Switch checked={lowStockOnly} onChange={(event) => setParams({ lowStock: event.target.checked, page: null })} />
          }
          label="Solo stock bajo"
        />
        <FormControlLabel
          control={
            <Switch
              checked={includeInactive}
              onChange={(event) => setParams({ inactive: event.target.checked, page: null })}
            />
          }
          label="Incluir inactivos"
        />
      </Card>

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {toApiError(error).message}
        </Alert>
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
        // El estado solo aporta cuando se listan también los inactivos
        columnVisibilityModel={{ isActive: includeInactive }}
        sx={{ '& .row-inactive': { color: 'text.disabled' } }}
        getRowClassName={({ row }) => (row.isActive ? '' : 'row-inactive')}
      />

      <ProductFormDialog
        key={`form-${formDialog.key}`}
        open={formDialog.open}
        product={formDialog.product}
        onClose={() => setFormDialog((d) => ({ ...d, open: false }))}
      />
      {stockDialog.product && (
        <StockAdjustmentDialog
          key={`stock-${stockDialog.key}`}
          open={stockDialog.open}
          product={stockDialog.product}
          onClose={() => setStockDialog((d) => ({ ...d, open: false }))}
        />
      )}
      <ConfirmDialog
        open={deleting !== null}
        title="Eliminar producto"
        message={
          <>
            Se eliminará <strong>{deleting?.sku}</strong> · {deleting?.name}. Los pedidos históricos conservan su nombre y
            precio. No se puede eliminar si tiene pedidos abiertos.
          </>
        }
        confirmLabel="Eliminar"
        confirmColor="error"
        loading={deletion.isLoading}
        error={deletion.error ? toApiError(deletion.error).message : null}
        onConfirm={confirmDelete}
        onClose={closeDelete}
      />
    </>
  )
}
