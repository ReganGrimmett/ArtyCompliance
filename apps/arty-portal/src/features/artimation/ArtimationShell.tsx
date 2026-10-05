import { canEditAutomation } from '../../services/api/artimationAutomationAuthoring'
import { artyPermissions as P } from '../../auth/permissions'
import { Alert, Box, Chip, Stack, Tab, Tabs } from '@mui/material'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import EnterpriseWorkspaceHeader from '../shared/enterprise/components/standard/EnterpriseWorkspaceHeader'
import { artimationRoot, canEnterArtimation, canReadArtimationOverview, canAuthorArtimation, legacyArtimationDestination } from './artimationWorkspaceModel'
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
  const entries = [
    ...(overview ? [{ label: 'Overview', path: artimationRoot }, { label: 'Artifact automations', path: `${artimationRoot}/automations` }] : []),
    ...(canEditAutomation(context) ? [{ label: 'Automation drafts', path: `${artimationRoot}/automations/drafts` }] : []),
    ...(canAuthorArtimation(context, P.artimationAutomationView) ? [{ label: 'Recipes', path: `${artimationRoot}/recipes` }] : []),
    ...(canAuthorArtimation(context, P.artimationScriptView) ? [{ label: 'Script Library', path: `${artimationRoot}/scripts` }] : []),
    ...(context.permissions.includes(P.artimationConnectionView) ? [{ label: 'Connections', path: `${artimationRoot}/connections` }] : []),
    ...(context.permissions.includes(P.artimationRunsView) ? [{ label: 'Runs', path: `${artimationRoot}/runs` }] : []),
    ...(context.permissions.includes(P.artimationAutomationView) ? [{ label: 'Schedules', path: `${artimationRoot}/schedules` }] : []),
    ...(canAuthorArtimation(context, P.artimationRunnerAdmin) ? [{ label: 'Runners', path: `${artimationRoot}/runners` }] : []),
    ...(canEditAutomation(context) ? [{ label: 'Settings', path: `${artimationRoot}/settings` }] : []),
  ]
  const selected = [...entries].sort((a, b) => b.path.length - a.path.length).find(entry => entry.path === artimationRoot
    ? location.pathname === entry.path : location.pathname === entry.path || location.pathname.startsWith(`${entry.path}/`))?.path ?? false
  return <Stack spacing={3} sx={{ width: '100%', minWidth: 0 }}>
    <EnterpriseWorkspaceHeader title="Artimation" description="Governed automation and evidence collection for the active workspace." />
    <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}>
      <Chip label={`Target: ${context.targetOrganizationName}`} sx={{ maxWidth: '100%', height: 'auto', '& .MuiChip-label': { whiteSpace: 'normal', py: 1 } }} />
      {context.actorOrganizationId !== context.targetOrganizationId &&
        <Chip variant="outlined" label={`Actor: ${context.actorOrganizationName ?? 'External actor'}`} />}
    </Stack>
    {entries.length > 0 && <Tabs value={selected} variant="scrollable" scrollButtons="auto" aria-label="Artimation sections">
      {entries.map(entry => <Tab key={entry.path} label={entry.label} value={entry.path} component={Link} to={entry.path} />)}
    </Tabs>}
    <Box sx={{ minWidth: 0 }}>
      {location.pathname === artimationRoot && !overview ? <Alert severity="info">Overview requires automation and Artifact viewing permissions. Choose an authorized section above.</Alert> : <Outlet />}
    </Box>
  </Stack>
}
