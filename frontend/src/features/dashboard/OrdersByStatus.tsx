import Box from '@mui/material/Box'
import Chip from '@mui/material/Chip'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableRow from '@mui/material/TableRow'
import { BarChart } from '@mui/x-charts/BarChart'
import { Link, useNavigate } from 'react-router'
import { formatMoney, formatNumber } from '../../lib/format'
import { orderStatusChartColor, orderStatusColor, orderStatusLabel } from '../orders/orderStatus'
import type { OrderStatusStat } from './types'

/** Pedidos por estado: gráfico de barras y tabla. Cada estado lleva al listado filtrado. */
export default function OrdersByStatus({ data }: { data: OrderStatusStat[] }) {
  const navigate = useNavigate()
  const labels = data.map((s) => orderStatusLabel[s.status])

  return (
    <Box>
      <BarChart
        height={200}
        layout="horizontal"
        dataset={data.map((s) => ({ label: orderStatusLabel[s.status], count: s.orderCount }))}
        yAxis={[
          {
            scaleType: 'band',
            dataKey: 'label',
            width: 90,
            colorMap: { type: 'ordinal', values: labels, colors: data.map((s) => orderStatusChartColor[s.status]) },
          },
        ]}
        series={[{ dataKey: 'count', label: 'Pedidos' }]}
        grid={{ vertical: true }}
        hideLegend
        onItemClick={(_event, item) => navigate(`/orders?status=${data[item.dataIndex].status}`)}
      />
      <Table size="small">
        <TableBody>
          {data.map((s) => (
            <TableRow
              key={s.status}
              hover
              onClick={() => navigate(`/orders?status=${s.status}`)}
              sx={{ cursor: 'pointer', '&:last-child td': { border: 0 } }}
            >
              <TableCell>
                {/* El chip es el enlace accesible por teclado; la fila entera también responde al clic */}
                <Chip
                  size="small"
                  clickable
                  component={Link}
                  to={`/orders?status=${s.status}`}
                  label={orderStatusLabel[s.status]}
                  color={orderStatusColor[s.status]}
                />
              </TableCell>
              <TableCell align="right">{formatNumber(s.orderCount)}</TableCell>
              <TableCell align="right">{formatMoney(s.totalAmount)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </Box>
  )
}
