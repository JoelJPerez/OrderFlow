import AnalyticsIcon from '@mui/icons-material/InsightsOutlined'
import InventoryIcon from '@mui/icons-material/Inventory2Outlined'
import LogoutIcon from '@mui/icons-material/Logout'
import MenuIcon from '@mui/icons-material/Menu'
import OrdersIcon from '@mui/icons-material/ReceiptLongOutlined'
import UsersIcon from '@mui/icons-material/PeopleAltOutlined'
import DashboardIcon from '@mui/icons-material/SpaceDashboardOutlined'
import AppBar from '@mui/material/AppBar'
import Box from '@mui/material/Box'
import Chip from '@mui/material/Chip'
import Divider from '@mui/material/Divider'
import Drawer from '@mui/material/Drawer'
import IconButton from '@mui/material/IconButton'
import List from '@mui/material/List'
import ListItemButton from '@mui/material/ListItemButton'
import ListItemIcon from '@mui/material/ListItemIcon'
import ListItemText from '@mui/material/ListItemText'
import Toolbar from '@mui/material/Toolbar'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { useState, type ReactElement } from 'react'
import { Link, Outlet, useLocation } from 'react-router'
import { useAppDispatch } from '../app/hooks'
import { loggedOut } from '../features/auth/authSlice'
import { roleLabel, type Capability } from '../features/auth/permissions'
import type { UserRole } from '../features/auth/types'
import { useCan, useCurrentUser } from '../features/auth/useAuth'
import Brand from './Brand'

const DRAWER_WIDTH = 248

interface NavItem {
  label: string
  to: string
  icon: ReactElement
  /** Si se indica, el ítem solo aparece para los roles con esa capacidad. */
  capability?: Capability
}

const navItems: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: <DashboardIcon /> },
  { label: 'Pedidos', to: '/orders', icon: <OrdersIcon /> },
  { label: 'Productos', to: '/products', icon: <InventoryIcon /> },
  { label: 'Analítica', to: '/analytics', icon: <AnalyticsIcon /> },
  { label: 'Usuarios', to: '/users', icon: <UsersIcon />, capability: 'manageUsers' },
]

const roleColor: Record<UserRole, 'primary' | 'secondary' | 'default'> = {
  Admin: 'primary',
  Operator: 'secondary',
  Viewer: 'default',
}

export default function AppLayout() {
  const user = useCurrentUser()
  const can = useCan()
  const dispatch = useAppDispatch()
  const { pathname } = useLocation()
  const [mobileOpen, setMobileOpen] = useState(false)

  const isActive = (to: string) => (to === '/' ? pathname === '/' : pathname.startsWith(to))

  const drawer = (
    <Box sx={{ display: 'flex', flexDirection: 'column', height: '100%' }}>
      <Toolbar>
        <Brand />
      </Toolbar>
      <Divider />
      <List sx={{ px: 1, pt: 1.5 }}>
        {navItems
          .filter((item) => !item.capability || can(item.capability))
          .map((item) => (
            <ListItemButton
              key={item.to}
              component={Link}
              to={item.to}
              selected={isActive(item.to)}
              onClick={() => setMobileOpen(false)}
              sx={{ borderRadius: 2, mb: 0.5 }}
            >
              <ListItemIcon sx={{ minWidth: 40 }}>{item.icon}</ListItemIcon>
              <ListItemText primary={item.label} />
            </ListItemButton>
          ))}
      </List>
      <Box sx={{ mt: 'auto', p: 2.5 }}>
        <Typography variant="caption" color="text.secondary">
          Empresa
        </Typography>
        <Typography variant="body2" sx={{ fontWeight: 600 }}>
          {user?.tenantName}
        </Typography>
      </Box>
    </Box>
  )

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh' }}>
      <AppBar
        position="fixed"
        color="inherit"
        elevation={0}
        sx={{
          width: { md: `calc(100% - ${DRAWER_WIDTH}px)` },
          ml: { md: `${DRAWER_WIDTH}px` },
          borderBottom: 1,
          borderColor: 'divider',
        }}
      >
        <Toolbar>
          <IconButton
            edge="start"
            aria-label="Abrir menú"
            onClick={() => setMobileOpen(true)}
            sx={{ mr: 1, display: { md: 'none' } }}
          >
            <MenuIcon />
          </IconButton>
          <Typography variant="subtitle1" noWrap sx={{ flexGrow: 1, fontWeight: 600 }}>
            {user?.tenantName}
          </Typography>
          {user && (
            <Box sx={{ display: { xs: 'none', sm: 'flex' }, alignItems: 'center', gap: 1 }}>
              <Typography variant="body2">{user.fullName}</Typography>
              <Chip size="small" label={roleLabel[user.role]} color={roleColor[user.role]} />
            </Box>
          )}
          <Tooltip title="Cerrar sesión">
            <IconButton aria-label="Cerrar sesión" onClick={() => dispatch(loggedOut())} sx={{ ml: 1 }}>
              <LogoutIcon />
            </IconButton>
          </Tooltip>
        </Toolbar>
      </AppBar>

      <Box component="nav" sx={{ width: { md: DRAWER_WIDTH }, flexShrink: { md: 0 } }}>
        <Drawer
          variant="temporary"
          open={mobileOpen}
          onClose={() => setMobileOpen(false)}
          sx={{ display: { xs: 'block', md: 'none' }, '& .MuiDrawer-paper': { width: DRAWER_WIDTH } }}
        >
          {drawer}
        </Drawer>
        <Drawer
          variant="permanent"
          open
          sx={{
            display: { xs: 'none', md: 'block' },
            '& .MuiDrawer-paper': { width: DRAWER_WIDTH, boxSizing: 'border-box' },
          }}
        >
          {drawer}
        </Drawer>
      </Box>

      <Box component="main" sx={{ flexGrow: 1, minWidth: 0, p: { xs: 2, sm: 3 } }}>
        <Toolbar />
        <Box sx={{ maxWidth: 1400, mx: 'auto' }}>
          <Outlet />
        </Box>
      </Box>
    </Box>
  )
}
