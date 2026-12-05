import Chip, { type ChipProps } from '@mui/material/Chip'
import { orderStatusColor, orderStatusLabel, type OrderStatus } from './orderStatus'

export default function OrderStatusChip({ status, size = 'small' }: { status: OrderStatus; size?: ChipProps['size'] }) {
  return (
    <Chip
      size={size}
      label={orderStatusLabel[status]}
      color={orderStatusColor[status]}
      variant={status === 'Draft' ? 'outlined' : 'filled'}
    />
  )
}
