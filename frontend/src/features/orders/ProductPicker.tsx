import Autocomplete from '@mui/material/Autocomplete'
import Box from '@mui/material/Box'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useState } from 'react'
import { formatMoney, formatNumber } from '../../lib/format'
import { useDebouncedCallback } from '../../lib/useDebouncedCallback'
import { useGetProductsQuery } from '../products/productsApi'
import type { Product } from '../products/types'

interface Props {
  value: Product | null
  onChange: (product: Product | null) => void
  /** Productos ya elegidos en otras líneas: no se pueden repetir. */
  excludeIds: string[]
  error?: string
}

/** Buscador de productos activos con su disponible; la búsqueda la hace la API. */
export default function ProductPicker({ value, onChange, excludeIds, error }: Props) {
  const [inputValue, setInputValue] = useState('')
  const [search, setSearch] = useState('')
  const applySearch = useDebouncedCallback((text: string) => setSearch(text.trim()), 300)

  // Sin includeInactive: un producto inactivo no se puede vender
  const { data, isFetching } = useGetProductsQuery({ search: search || undefined, page: 1, pageSize: 20 })

  return (
    <Autocomplete
      value={value}
      onChange={(_event, product) => onChange(product)}
      inputValue={inputValue}
      onInputChange={(_event, text, reason) => {
        setInputValue(text)
        if (reason === 'input') applySearch(text)
      }}
      options={data?.items ?? []}
      filterOptions={(options) => options}
      getOptionLabel={(product) => `${product.sku} · ${product.name}`}
      isOptionEqualToValue={(option, selected) => option.id === selected.id}
      getOptionDisabled={(product) => excludeIds.includes(product.id) || product.quantityAvailable <= 0}
      loading={isFetching}
      loadingText="Buscando…"
      noOptionsText="Sin productos activos que coincidan"
      renderOption={({ key, ...props }, product) => (
        <Box component="li" key={key} {...props}>
          <Box>
            <Typography variant="body2" sx={{ fontWeight: 600 }}>
              {product.sku} · {product.name}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              {formatMoney(product.unitPrice)} · disponible {formatNumber(product.quantityAvailable)}
              {excludeIds.includes(product.id) && ' · ya está en el pedido'}
            </Typography>
          </Box>
        </Box>
      )}
      renderInput={(params) => (
        <TextField {...params} label="Producto" error={Boolean(error)} helperText={error} />
      )}
    />
  )
}
