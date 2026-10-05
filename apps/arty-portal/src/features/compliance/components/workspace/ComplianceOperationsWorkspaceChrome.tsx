import { useState, type ReactNode } from 'react'
import {
  Alert,
  Box,
  Breadcrumbs,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  Typography,
} from '@mui/material'
import { useLocation, useNavigate } from 'react-router-dom'
import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import { WorkspaceSettingsAction } from '../../../settings/WorkspaceSettingsNavigation'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { canComplianceOperation } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import {
  complianceWorkspaceNavigation, complianceNavigationSelected, isComplianceOperationsLocation,
} from '../../models/complianceOperationsWorkspaceGuiModel'
import {
  complianceInventoryAreaDefinition,
  parseComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'
import ComplianceOperationsPendingChangeBanner from './ComplianceOperationsPendingChangeBanner'
import ComplianceOperationsSourceHealthPanel from './ComplianceOperationsSourceHealthPanel'

export default function ComplianceOperationsWorkspaceChrome({ children }: { children: ReactNode }) {
  const location = useLocation()
  const navigate = useNavigate()
  const runtime = useComplianceWorkspace()
  const [sourcesOpen, setSourcesOpen] = useState(false)
  const here = isComplianceOperationsLocation(location.pathname)
  const strictRoute = location.pathname === '/compliance' || location.pathname.startsWith('/compliance/')
  const rootOverviewRoute = location.pathname === '/compliance'
  const can = (permission: string) => Boolean(runtime.scope && canComplianceOperation(runtime.access, runtime.scope, permission))
  if (!here) return children
  // Existing external-grant Finding deep links retain their existing authorization boundary.
  if (!strictRoute && !can(P.workspaceView)) return children
  if (!runtime.scope) return <Alert severity="warning">Select an authorized Compliance Operations workspace.</Alert>
  const entries =
    complianceWorkspaceNavigation(
      runtime.access,
      runtime.scope,
    )

  const inventoryRoute =
    location.pathname.startsWith(
      '/compliance/inventory',
    )

  const inventoryState =
    location.pathname ===
      '/compliance/inventory'
      ? parseComplianceInventoryQueryState(
          new URLSearchParams(
            location.search,
          ),
        )
      : null

  const activeEntry =
    entries.find(
      entry =>
        complianceNavigationSelected(
          entry,
          location.pathname,
        ),
    )

  const breadcrumbLabel =
    location.pathname === '/compliance/artimation' || location.pathname.startsWith('/compliance/artimation/')
      ? 'Artimation'
      : inventoryRoute
      ? 'Asset Inventory'
      : location.pathname.startsWith(
            '/compliance/scheduled-reviews',
          )
        ? 'Scheduled reviews'
        : activeEntry?.label ??
          'Overview'
  return (
    <Stack
      spacing={2.5}
      data-testid="compliance-operations-density-root"
      sx={{
        minWidth: 0,
      }}
    >
      <Stack
        spacing={1.25}
        data-testid="compliance-workspace-command-bar"
        sx={{
          minWidth: 0,
        }}
      >
        <ComplianceOperationsPendingChangeBanner />

         {!rootOverviewRoute && (
           <Breadcrumbs
           aria-label="Breadcrumb"
           separator="/"
           sx={{
             minWidth: 0,
             px: 0.25,
           }}
         >
           <Button
             variant="text"
             size="small"
             onClick={() =>
               navigate(
                 '/compliance',
               )
             }
             sx={{
               minWidth: 0,
               px: 0.5,
               textTransform: 'none',
               fontWeight: 600,
             }}
           >
             Compliance Operations
           </Button>

           {inventoryState && (
             <Button
               variant="text"
               size="small"
               onClick={() =>
                 navigate(
                   '/compliance/inventory',
                 )
               }
               sx={{
                 minWidth: 0,
                 px: 0.5,
                 textTransform: 'none',
                 fontWeight: 600,
               }}
             >
               Asset Inventory
             </Button>
           )}

           <Typography
             variant="body2"
             sx={{
               fontWeight: 700,
             }}
           >
             {
               inventoryState
                 ? complianceInventoryAreaDefinition(
                     inventoryState.area,
                   ).label
                 : breadcrumbLabel
             }
           </Typography>
           </Breadcrumbs>
         )}
        <Box
          role="group"
          aria-label="Compliance Operations workspace tools"
          sx={{
            display: 'flex',
            justifyContent: 'flex-end',
            alignItems: 'center',
            gap: 1,
            flexWrap: 'wrap',
            minWidth: 0,
          }}
        >
          {can(P.sourcesViewHealth) && (
            <ArtyActionButton
              intent="open"
              variant="outlined"
              onClick={() =>
                setSourcesOpen(
                  true,
                )
              }
            >
              Sources
            </ArtyActionButton>
          )}

          <ArtyActionButton
            intent="refresh"
            variant="outlined"
            onClick={
              runtime.refresh
            }
            loading={
              runtime.loading
            }
            tooltip="Refresh persisted workspace status. This does not start external synchronization."
          >
            Refresh status
          </ArtyActionButton>

          <WorkspaceSettingsAction
            workspaceKey="compliance-operations"
          />
        </Box>



        {runtime.error && (
          <Alert severity="error">
            {runtime.error}
          </Alert>
        )}
      </Stack>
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
