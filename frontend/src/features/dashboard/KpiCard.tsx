import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import Typography from '@mui/material/Typography'
import type { ReactElement, ReactNode } from 'react'
import { Link } from 'react-router'

interface Props {
  title: string
  value: string
  caption?: ReactNode
  icon: ReactElement
  /** Si se indica, la tarjeta lleva al detalle (p. ej. el listado filtrado). */
  to?: string
  tone?: 'primary' | 'warning'
}

export default function KpiCard({ title, value, caption, icon, to, tone = 'primary' }: Props) {
  const content = (
    <CardContent>
      <Box sx={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: 2 }}>
        <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 500 }}>
          {title}
        </Typography>
        <Avatar
          variant="rounded"
          sx={{ width: 36, height: 36, bgcolor: tone === 'warning' ? 'warning.main' : 'primary.main' }}
        >
          {icon}
        </Avatar>
      </Box>
      <Typography variant="h4" component="p" sx={{ mt: 1 }}>
        {value}
      </Typography>
      {caption && (
        <Typography variant="body2" color="text.secondary" component="div" sx={{ mt: 0.5 }}>
          {caption}
        </Typography>
      )}
    </CardContent>
  )

  return (
    <Card sx={{ height: '100%' }}>
      {to ? (
        <CardActionArea component={Link} to={to} sx={{ height: '100%' }}>
          {content}
        </CardActionArea>
      ) : (
        content
      )}
    </Card>
  )
}
