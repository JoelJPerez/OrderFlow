import Button from '@mui/material/Button'
import { createBrowserRouter, Link } from 'react-router'
import AppLayout from '../components/AppLayout'
import LoadingScreen from '../components/LoadingScreen'
import RouteErrorPage from '../components/RouteErrorPage'
import StatusScreen from '../components/StatusScreen'
import RequireAuth from '../features/auth/RequireAuth'
import RequireCapability from '../features/auth/RequireCapability'

// Las pantallas se cargan bajo demanda (code splitting por ruta)
export const router = createBrowserRouter([
  {
    path: '/login',
    lazy: { Component: async () => (await import('../features/auth/LoginPage')).default },
    hydrateFallbackElement: <LoadingScreen fullScreen />,
  },
  {
    path: '/',
    element: <RequireAuth />,
    errorElement: <RouteErrorPage />,
    hydrateFallbackElement: <LoadingScreen fullScreen />,
    children: [
      {
        element: <AppLayout />,
        children: [
          {
            index: true,
            lazy: { Component: async () => (await import('../features/dashboard/DashboardPage')).default },
          },
          {
            path: 'products',
            lazy: { Component: async () => (await import('../features/products/ProductsPage')).default },
          },
          {
            path: 'orders',
            lazy: { Component: async () => (await import('../features/orders/OrdersPage')).default },
          },
          {
            path: 'orders/new',
            element: <RequireCapability capability="manageOrders" />,
            children: [
              {
                index: true,
                lazy: { Component: async () => (await import('../features/orders/CreateOrderPage')).default },
              },
            ],
          },
          {
            path: 'orders/:id',
            lazy: { Component: async () => (await import('../features/orders/OrderDetailPage')).default },
          },
          {
            path: 'analytics',
            lazy: { Component: async () => (await import('../features/analytics/AnalyticsPage')).default },
          },
          {
            path: 'users',
            element: <RequireCapability capability="manageUsers" />,
            children: [
              {
                index: true,
                lazy: { Component: async () => (await import('../features/users/UsersPage')).default },
              },
            ],
          },
          {
            path: '*',
            element: (
              <StatusScreen
                title="Página no encontrada"
                message="La dirección no corresponde a ninguna pantalla de OrderFlow."
                action={
                  <Button component={Link} to="/" variant="contained">
                    Ir al inicio
                  </Button>
                }
              />
            ),
          },
        ],
      },
    ],
  },
])
