import { createBrowserRouter } from 'react-router'
import { LoginPage } from '@/modules/auth/pages/LoginPage'
import { DashboardPage } from '@/modules/dashboard/pages/DashboardPage'
import { DeliveriesPage } from '@/modules/deliveries/pages/DeliveriesPage'
import { DeliveryDetailPage } from '@/modules/deliveries/pages/DeliveryDetailPage'
import { ComingSoonPage } from '@/modules/placeholder/ComingSoonPage'
import { CreateShipmentPage } from '@/modules/shipments/pages/CreateShipmentPage'
import { ShipmentDetailPage } from '@/modules/shipments/pages/ShipmentDetailPage'
import { ShipmentsPage } from '@/modules/shipments/pages/ShipmentsPage'
import { TrackingPage } from '@/modules/tracking/pages/TrackingPage'
import { Roles } from '@/shared/auth/roles'
import { AppLayout } from './AppLayout'
import { RequireAuth, RequireRole } from './guards'

/**
 * Mapa de URLs → páginas. React Router elige la ruta más específica ("nuevo" gana a ":trackingNumber").
 *
 * Quién puede ver qué (espejo de las políticas de la API, Api/Security/Policies.cs):
 *   público          → /login, /rastreo (GET /api/tracking/{n} es anónimo y no trae datos personales)
 *   cualquier sesión → /envios/* (Customer ve solo los suyos: lo filtra la API, no el front)
 *   solo Admin       → / (Dashboard), /entregas/*
 */
export const router = createBrowserRouter([
  // Fuera de AppLayout: la pantalla de login no lleva menú ni buscador.
  { path: '/login', element: <LoginPage /> },
  {
    element: <AppLayout />,
    children: [
      { path: '/rastreo', element: <TrackingPage /> },
      { path: '/rastreo/:trackingNumber', element: <TrackingPage /> },
      {
        element: <RequireAuth />,
        children: [
          { path: '/envios', element: <ShipmentsPage /> },
          { path: '/envios/nuevo', element: <CreateShipmentPage /> },
          { path: '/envios/:trackingNumber', element: <ShipmentDetailPage /> },
          {
            element: <RequireRole role={Roles.Admin} />,
            children: [
              { path: '/', element: <DashboardPage /> },
              { path: '/entregas', element: <DeliveriesPage /> },
              { path: '/entregas/:id', element: <DeliveryDetailPage /> },
            ],
          },
        ],
      },
      {
        path: '*',
        element: <ComingSoonPage title="Página no encontrada" missing="La dirección que buscas no existe." />,
      },
    ],
  },
])
