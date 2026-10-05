import { lazy, Suspense } from 'react'
import { Alert } from '@mui/material'

const SettingsEditor = lazy(() => import('../features/compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage'))

export default function DeferredComplianceOperationsSettings() {
  return <Suspense fallback={<Alert severity="info" role="status">Loading workspace Settings</Alert>}><SettingsEditor /></Suspense>
}
