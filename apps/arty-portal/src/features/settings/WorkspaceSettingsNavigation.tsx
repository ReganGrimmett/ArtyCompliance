import { Suspense, type ReactNode } from 'react'
import { Alert, Box, Breadcrumbs, Card, CardContent, Chip, Link, Skeleton, Stack, Typography } from '@mui/material'
import { Link as RouterLink, Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import ArtyActionButton from '../../components/actions/ArtyActionButton'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions, hasPermission } from '../../auth/permissions'
import { useWorkspaceSettingsCatalog } from './WorkspaceSettingsContext'
import { centralWorkspaceSettingsPath, workspaceSettingsRegistration } from './workspaceSettingsRegistry'

function SettingsLoading() {
  return <Skeleton variant="rounded" height={100} aria-label="Loading authorized workspace settings" />
}

function SettingsLoadError({ message, retry }: { message: string; retry: () => void }) {
  return (
    <Alert severity="error" action={
      <ArtyActionButton intent="refresh" onClick={retry}>Refresh</ArtyActionButton>
    }>
      {message}
    </Alert>
  )
}

/** Only the hub gate is widened; existing administrative actions keep their own permissions. */
export function SettingsHubRoute({ children }: { children: ReactNode }) {
  const { context } = useArtySession()
  const location = useLocation()
  const catalog = useWorkspaceSettingsCatalog()
  if (hasPermission(context?.permissions, artyPermissions.organizationManage)) return children
  if (catalog.loading) return <SettingsLoading />
  if (catalog.error) return <SettingsLoadError message={catalog.error} retry={catalog.reload} />
  if (catalog.entries.length > 0) return children
  return <Navigate to="/access-denied" replace state={{
    from: `${location.pathname}${location.search}${location.hash}`,
  }} />
}

export function WorkspaceSettingsAction({ workspaceKey }: { workspaceKey: string }) {
  const catalog = useWorkspaceSettingsCatalog()
  const navigate = useNavigate()
  const registration = workspaceSettingsRegistration(workspaceKey)
  const entry = catalog.entries.find(value => value.key === workspaceKey)
  if (!entry || !registration) return null
  return (
    <ArtyActionButton
      intent="settings"
      aria-label={`${registration.title} settings`}
      tooltip={`View or manage settings for ${entry.targetName}.`}
      onClick={() => navigate(registration.canonicalPath)}
    >
      Settings
    </ArtyActionButton>
  )
}

export function WorkspaceSettingsDirectory() {
  const catalog = useWorkspaceSettingsCatalog()
  const navigate = useNavigate()
  if (catalog.loading) return <SettingsLoading />
  if (catalog.error) return <SettingsLoadError message={catalog.error} retry={catalog.reload} />
  if (catalog.entries.length === 0) return null

  return (
    <Box component="section" aria-label="Workspace settings">
      <Stack direction="row" spacing={2} sx={{ alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
        <Typography variant="h5" component="h2">Workspace settings</Typography>
        <ArtyActionButton intent="refresh" onClick={catalog.reload}
          tooltip="Reload settings access from Arty. This does not synchronize an external data source.">
          Refresh
        </ArtyActionButton>
      </Stack>
      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', xl: 'repeat(2,minmax(0,1fr))' }, gap: 2 }}>
        {catalog.entries.map(entry => {
          const registration = workspaceSettingsRegistration(entry.key)
          if (!registration) return null
          return (
            <Card key={entry.key} variant="outlined" sx={{ minWidth: 0 }}>
              <CardContent>
                <Stack spacing={2}>
                  <Typography variant="h6" component="h3">{registration.title}</Typography>
                  <Typography color="text.secondary">{registration.description}</Typography>
                  <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
                    <Chip variant="outlined" label={`Target: ${entry.targetName}`} />
                    <Chip variant="outlined" label={entry.targetKind === 'ProviderSelf' ? 'Provider self settings' : 'Organization settings'} />
                  </Stack>
                  <Typography variant="body2">Select a section. Only sections available to your current access are shown.</Typography>
                  <Stack spacing={1}>
                    {entry.sections.map(section => (
                      <Box key={section.key} sx={{
                        display: 'flex', alignItems: 'center', justifyContent: 'space-between',
                        gap: 1, flexWrap: 'wrap', pb: 1, borderBottom: '1px solid', borderColor: 'divider',
                      }}>
                        <Box>
                          <Typography sx={{ fontWeight: 650 }}>{section.label}</Typography>
                          <Typography variant="body2" color="text.secondary">
                            {section.group} | Permission: {section.canManage ? 'View and manage' : 'View only'}
                          </Typography>
                        </Box>
                        <ArtyActionButton intent="open" aria-label={`Open ${section.label} settings`}
                          onClick={() => navigate(centralWorkspaceSettingsPath(entry.key, section.key))}>
                          Open
                        </ArtyActionButton>
                      </Box>
                    ))}
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
          )
        })}
      </Box>
    </Box>
  )
}

export function RegisteredWorkspaceSettingsPage() {
  const { workspaceKey = '' } = useParams()
  const registration = workspaceSettingsRegistration(workspaceKey)
  const catalog = useWorkspaceSettingsCatalog()
  if (!registration) return <Alert severity="warning">This workspace has no registered settings page.</Alert>
  if (catalog.loading) return <SettingsLoading />
  if (catalog.error) return <SettingsLoadError message={catalog.error} retry={catalog.reload} />
  if (!catalog.entries.some(entry => entry.key === workspaceKey)) return <Navigate to="/access-denied" replace />
  const Component = registration.component
  return (
    <Stack spacing={2}>
      <Breadcrumbs aria-label="Settings breadcrumb">
        <Link component={RouterLink} to="/settings">Settings</Link>
        <Typography color="text.primary">{registration.title}</Typography>
      </Breadcrumbs>
      <Suspense fallback={<SettingsLoading />}>
        <Component />
      </Suspense>
    </Stack>
  )
}
