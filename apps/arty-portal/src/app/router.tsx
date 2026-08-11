import {
  createBrowserRouter,
  Navigate,
} from 'react-router-dom'

import AppLayout from '../components/layout/AppLayout'
import ProtectedRoute from '../auth/ProtectedRoute'

import DashboardPage from '../features/dashboard/DashboardPage'
import ArtifactsPage from '../features/artifacts/ArtifactsPage'
import AssessmentsPage from '../features/assessments/AssessmentsPage'
import ReportsPage from '../features/reports/ReportsPage'
import SettingsPage from '../features/settings/SettingsPage'
import LoginPage from '../features/auth/LoginPage'
import AuthTestPage from '../features/auth/AuthTestPage'

export const router =
  createBrowserRouter([
    {
      path: '/login',
      element: <LoginPage />,
    },
    {
      path: '/auth-test',
      element: <AuthTestPage />,
    },
    {
      path: '/',
      element: (
        <ProtectedRoute>
          <AppLayout />
        </ProtectedRoute>
      ),
      children: [
        {
          index: true,
          element: (
            <Navigate
              to="/dashboard"
              replace
            />
          ),
        },
        {
          path: 'dashboard',
          element: <DashboardPage />,
        },
        {
          path: 'assessments',
          element: <AssessmentsPage />,
        },
        {
          path: 'artifacts',
          element: <ArtifactsPage />,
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
    {
      path: '*',
      element: (
        <Navigate
          to="/dashboard"
          replace
        />
      ),
    },
  ])
