import { useState, type ReactNode } from 'react'
import { Alert, Box, Dialog, DialogActions, DialogContent, DialogTitle, Paper, Stack } from '@mui/material'
import { useLocation, useNavigate } from 'react-router-dom'
import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import { WorkspaceSettingsAction } from '../../../settings/WorkspaceSettingsNavigation'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { canComplianceOperation } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import {
  complianceWorkspaceNavigation, complianceNavigationSelected, isComplianceOperationsLocation,
} from '../../models/complianceOperationsWorkspaceGuiModel'
import ComplianceOperationsPendingChangeBanner from './ComplianceOperationsPendingChangeBanner'
import ComplianceOperationsSourceHealthPanel from './ComplianceOperationsSourceHealthPanel'

export default function ComplianceOperationsWorkspaceChrome({ children }: { children: ReactNode }) {
  const location = useLocation()
  const navigate = useNavigate()
  const runtime = useComplianceWorkspace()
  const [sourcesOpen, setSourcesOpen] = useState(false)
  const here = isComplianceOperationsLocation(location.pathname)
  const strictRoute = location.pathname === '/compliance' || location.pathname.startsWith('/compliance/')
  const can = (permission: string) => Boolean(runtime.scope && canComplianceOperation(runtime.access, runtime.scope, permission))
  if (!here) return children
  // Existing external-grant Finding deep links retain their existing authorization boundary.
  if (!strictRoute && !can(P.workspaceView)) return children
  if (!runtime.scope) return <Alert severity="warning">Select an authorized Compliance Operations workspace.</Alert>
  const entries = complianceWorkspaceNavigation(runtime.access, runtime.scope)
  return (
    <Stack spacing={2.5} sx={{ minWidth: 0 }}>
      <Box
        data-testid="compliance-pending-change-sticky"
        sx={{
          position: 'sticky',
          top: { xs: 56, md: 60, xl: 64 },
          zIndex: 10,
          minWidth: 0,
        }}
      >
        <ComplianceOperationsPendingChangeBanner />
      </Box>
      <Paper variant="outlined" sx={{
        bgcolor: 'background.paper', p: { xs: 1, md: 1.5 }, minWidth: 0,
      }}>
        <Stack spacing={1.5}>
          <Stack direction={{ xs: 'column', lg: 'row' }} spacing={1.5} sx={{ alignItems: { lg: 'center' } }}>
            <Box component="nav" aria-label="Compliance Operations workspace navigation"
              sx={{ display: 'flex', gap: 0.5, overflowX: 'auto', minWidth: 0, flex: 1, py: 0.5 }}>
              {entries.map(entry => (
                <ArtyActionButton key={entry.key} intent="navigate"
                  variant={complianceNavigationSelected(entry, location.pathname) ? 'contained' : 'text'}
                  disabled={!entry.enabled} disabledReason={entry.unavailableReason}
                  aria-current={complianceNavigationSelected(entry, location.pathname) ? 'page' : undefined}
                  onClick={() => navigate(entry.path)} sx={{ whiteSpace: 'nowrap', flexShrink: 0, minHeight: 44 }}>
                  {entry.label}
                </ArtyActionButton>
              ))}
            </Box>
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
              {can(P.scheduledReviewsView) &&
                <ArtyActionButton intent="open" variant="text" onClick={() => navigate('/compliance/scheduled-reviews')}>
                  Scheduled reviews
                </ArtyActionButton>}
              <ArtyActionButton intent="refresh" onClick={runtime.refresh} loading={runtime.loading}
                tooltip="Refresh persisted workspace status. This does not start external synchronization.">
                Refresh status
              </ArtyActionButton>
              {can(P.sourcesViewHealth) &&
                <ArtyActionButton intent="open" onClick={() => setSourcesOpen(true)}>Sources</ArtyActionButton>}
              <WorkspaceSettingsAction workspaceKey="compliance-operations" />
            </Stack>
          </Stack>
          {runtime.error && <Alert severity="error">{runtime.error}</Alert>}
        </Stack>
      </Paper>
      {children}
      <Dialog open={sourcesOpen} onClose={() => setSourcesOpen(false)} maxWidth="lg" fullWidth
        aria-labelledby="compliance-sources-title">
        <DialogTitle id="compliance-sources-title">Source operations</DialogTitle>
        <DialogContent dividers>{sourcesOpen && <ComplianceOperationsSourceHealthPanel />}</DialogContent>
        <DialogActions>
          <ArtyActionButton intent="neutral" onClick={() => setSourcesOpen(false)}>Close</ArtyActionButton>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
