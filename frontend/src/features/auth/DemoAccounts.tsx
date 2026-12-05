import Box from '@mui/material/Box'
import Chip from '@mui/material/Chip'
import Divider from '@mui/material/Divider'
import Typography from '@mui/material/Typography'
import { roleLabel } from './permissions'
import type { UserRole } from './types'

// Usuarios del seed de desarrollo (README). Este panel solo se incluye en modo desarrollo.
const DEMO_PASSWORD = 'Password123!'

const accounts: { email: string; role: UserRole; tenant: string }[] = [
  { email: 'admin@acme.com', role: 'Admin', tenant: 'Acme' },
  { email: 'operator@acme.com', role: 'Operator', tenant: 'Acme' },
  { email: 'viewer@acme.com', role: 'Viewer', tenant: 'Acme' },
  { email: 'admin@globex.com', role: 'Admin', tenant: 'Globex' },
  { email: 'operator@globex.com', role: 'Operator', tenant: 'Globex' },
]

export default function DemoAccounts({ onPick }: { onPick: (email: string, password: string) => void }) {
  return (
    <Box sx={{ mt: 3 }}>
      <Divider>
        <Typography variant="caption" color="text.secondary">
          Cuentas demo
        </Typography>
      </Divider>
      <Box sx={{ mt: 1.5, display: 'flex', flexWrap: 'wrap', gap: 1, justifyContent: 'center' }}>
        {accounts.map((account) => (
          <Chip
            key={account.email}
            label={`${account.tenant} · ${roleLabel[account.role]}`}
            variant="outlined"
            onClick={() => onPick(account.email, DEMO_PASSWORD)}
          />
        ))}
      </Box>
    </Box>
  )
}
