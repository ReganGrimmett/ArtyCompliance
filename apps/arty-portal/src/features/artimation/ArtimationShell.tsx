import { Alert, Box, Chip, Stack, Tab, Tabs } from '@mui/material'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import EnterpriseWorkspaceHeader from '../shared/enterprise/components/standard/EnterpriseWorkspaceHeader'
import { artimationRoot, canEnterArtimation, canReadArtimationOverview, legacyArtimationDestination } from './artimationWorkspaceModel'
import { Link } from 'react-router-dom'

export function LegacyArtimationRedirect() {
  const location = useLocation()
  return <Navigate replace to={legacyArtimationDestination(location.pathname, location.search, location.hash)} />
}
export default function ArtimationShell() {
  const session = useArtySession()
  const location = useLocation()
  const context = session.context
  if (session.busy || session.initializing) return <Alert severity="info" role="status">Changing workspace</Alert>
  if (!context) return <Navigate replace to="/login" />
  if (!canEnterArtimation(context.permissions)) return <Navigate replace to="/access-denied" />
  const overview = canReadArtimationOverview(context.permissions)
  const selected = location.pathname.includes('/automations') ? `${artimationRoot}/automations` : artimationRoot
  return <Stack spacing={3} sx={{ width: '100%', minWidth: 0 }}>
    <EnterpriseWorkspaceHeader title="Artimation" description="Governed automation and evidence collection for the active workspace." />
    <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}>
      <Chip label={`Target: ${context.targetOrganizationName}`} sx={{ maxWidth: '100%', height: 'auto', '& .MuiChip-label': { whiteSpace: 'normal', py: 1 } }} />
      {context.actorOrganizationId !== context.targetOrganizationId &&
        <Chip variant="outlined" label={`Actor: ${context.actorOrganizationName ?? 'External actor'}`} />}
    </Stack>
    {overview && <Tabs value={selected} variant="scrollable" scrollButtons="auto" aria-label="Artimation sections">
      <Tab label="Overview" value={artimationRoot} component={Link} to={artimationRoot} />
      <Tab label="Artifact automations" value={`${artimationRoot}/automations`} component={Link} to={`${artimationRoot}/automations`} />
    </Tabs>}
    <Box sx={{ minWidth: 0 }}>
      {overview ? <Outlet /> : <Alert severity="info">Overview requires automation and Artifact viewing permissions. Your authorized Artimation capabilities remain governed by workspace permissions.</Alert>}
    </Box>
  </Stack>
}