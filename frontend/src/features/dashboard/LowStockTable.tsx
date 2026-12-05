import CheckCircleOutlineIcon from '@mui/icons-material/CheckCircleOutlined'
import Box from '@mui/material/Box'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { formatNumber } from '../../lib/format'
import type { LowStockProduct } from './types'

export default function LowStockTable({ products }: { products: LowStockProduct[] }) {
  if (products.length === 0) {
    return (
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, px: 2, pb: 2, color: 'success.main' }}>
        <CheckCircleOutlineIcon fontSize="small" />
        <Typography variant="body2">Ningún producto está en o bajo su punto de reorden.</Typography>
      </Box>
    )
  }

  return (
    <TableContainer>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>SKU</TableCell>
            <TableCell>Producto</TableCell>
            <TableCell align="right">Disponible</TableCell>
            <TableCell align="right">Punto de reorden</TableCell>
            <TableCell align="right">En bodega</TableCell>
            <TableCell align="right">Reservado</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {products.map((p) => (
            <TableRow key={p.id}>
              <TableCell sx={{ fontFamily: 'monospace' }}>{p.sku}</TableCell>
              <TableCell>{p.name}</TableCell>
              <TableCell align="right" sx={{ color: 'warning.dark', fontWeight: 600 }}>
                {formatNumber(p.quantityAvailable)}
              </TableCell>
              <TableCell align="right">{formatNumber(p.reorderPoint)}</TableCell>
              <TableCell align="right">{formatNumber(p.quantityOnHand)}</TableCell>
              <TableCell align="right">{formatNumber(p.quantityReserved)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
