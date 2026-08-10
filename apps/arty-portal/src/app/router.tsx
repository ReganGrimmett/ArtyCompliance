import { createBrowserRouter, Navigate } from 'react-router-dom'

import AppLayout from '../components/layout/AppLayout'
import DashboardPage from '../features/dashboard/DashboardPage'
import ArtifactsPage from '../features/artifacts/ArtifactsPage'
import AssessmentsPage from '../features/assessments/AssessmentsPage'
import ReportsPage from '../features/reports/ReportsPage'
import SettingsPage from '../features/settings/SettingsPage'
import AuthTestPage from '../features/auth/AuthTestPage'

export const router = createBrowserRouter([
  {
    path: '/auth-test',
    element: <AuthTestPage />,
  },
  {
    path: '/',
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/dashboard" replace />,
      },
      {
        path: 'dashboard',
        element: <DashboardPage />,
      },
      {
        path: 'artifacts',
        element: <ArtifactsPage />,
      },
      {
        path: 'assessments',
        element: <AssessmentsPage />,
      },
      {
        path: 'reports',
        element: <ReportsPage />,
      },
      {
        path: 'settings',
        element: <SettingsPage />,
      },
    ],
  },
])
