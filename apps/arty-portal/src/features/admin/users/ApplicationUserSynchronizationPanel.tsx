import { useEffect, useMemo, useState } from 'react'
import ExpandMoreRoundedIcon from '@mui/icons-material/ExpandMoreRounded'
import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Alert,
  Box,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'
import ArtyActionButton from '../../../components/actions/ArtyActionButton'
import { artyPermissions as P } from '../../../auth/permissions'
import {
  approveApplicationUserSyncSource,
  disableApplicationUserSyncSource,
  getApplicationUserSyncConfigurationOptions,
  getApplicationUserSyncHealth,
  getApplicationUserSyncRuns,
  getApplicationUserSyncSourceHistory,
  getApplicationUserSyncSources,
  synchronizeApplicationUsers,
  type ApplicationUserSyncConfigurationOptions,
  type ApplicationUserSyncHealth,
  type ApplicationUserSyncRuns,
  type ApplicationUserSyncSource,
  type ApplicationUserSyncSourceHistory,
} from '../../../services/api/applicationUsers'
import type { ApplicationUsersScope } from './applicationUsersModel'

type Props = Readonly<{
  scope: ApplicationUsersScope
  scopeKey: string
  readScope: () => ApplicationUsersScope | null
  refreshRevision: number
  onDirectoryRefresh: () => void
}>

type Loaded = Readonly<{
  key: string
  options: ApplicationUserSyncConfigurationOptions
  sources: readonly ApplicationUserSyncSource[]
  error: string | null
}>

type DetailLoaded = Readonly<{
  key: string
  health: ApplicationUserSyncHealth
  runs: ApplicationUserSyncRuns
  history: ApplicationUserSyncSourceHistory
  error: string | null
}>

type ConfigureDraft = Readonly<{
  authorityId: string
  connectionKey: string
  roleId: string
  reason: string
}>

function formatDate(value: string | null | undefined) {
  if (!value) return 'Not recorded'
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime())
    ? 'Not recorded'
    : new Intl.DateTimeFormat(undefined, {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(parsed)
}

function hasControlCharacter(value: string) {
  return Array.from(value).some(character => {
    const code = character.charCodeAt(0)
    return code < 0x20 || code === 0x7f
  })
}

function validReason(value: string) {
  const trimmed = value.trim()
  return trimmed.length > 0 &&
    trimmed.length <= 400 &&
    !hasControlCharacter(value)
}

function connectionKey(connectionId: string, connectionVersionId: string) {
  return `${connectionId}:${connectionVersionId}`
}

function statusColor(value: string): 'success' | 'error' | 'warning' | 'info' | 'default' {
  switch (value) {
    case 'Succeeded':
    case 'Approved':
      return 'success'
    case 'Failed':
      return 'error'
    case 'Running':
      return 'info'
    case 'Disabled':
      return 'warning'
    default:
      return 'default'
  }
}

export default function ApplicationUserSynchronizationPanel({
  scope,
  scopeKey,
  readScope,
  refreshRevision,
  onDirectoryRefresh,
}: Props) {
  const canManage = scope.context.permissions.includes(P.usersManage)
  const [localRevision, setLocalRevision] = useState(0)
  const loadKey = JSON.stringify([scopeKey, refreshRevision, localRevision])
  const [loaded, setLoaded] = useState<Loaded | null>(null)
  const current = loaded?.key === loadKey ? loaded : null
  const [selectedSourceId, setSelectedSourceId] = useState<string | null>(null)
  const selectedSource = current?.sources.find(item => item.sourceId === selectedSourceId)
    ?? current?.sources[0]
    ?? null

  const [detail, setDetail] = useState<DetailLoaded | null>(null)
  const detailKey = selectedSource
    ? JSON.stringify([loadKey, selectedSource.sourceId])
    : null
  const currentDetail = detailKey && detail?.key === detailKey ? detail : null

  const [configureDraft, setConfigureDraft] = useState<ConfigureDraft | null>(null)
  const [syncReason, setSyncReason] = useState<string | null>(null)
  const [disableReason, setDisableReason] = useState<string | null>(null)
  const [busyAction, setBusyAction] = useState<string | null>(null)
  const [actionMessage, setActionMessage] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

  useEffect(() => {
    if (!canManage) return
    const controller = new AbortController()
    let active = true

    const fallbackOptions: ApplicationUserSyncConfigurationOptions = {
      targetKind: scope.target.kind,
      targetId: scope.target.id,
      enterpriseApplicationId: '00000000-0000-0000-0000-000000000000',
      enterpriseApplicationName: 'Arty enterprise application',
      authorities: [],
      connections: [],
      roles: [],
    }

    const load = async () => {
      try {
        const sources = await getApplicationUserSyncSources(readScope, controller.signal)
        if (!active || controller.signal.aborted) return

        let options = fallbackOptions
        let optionsError: string | null = null
        try {
          options = await getApplicationUserSyncConfigurationOptions(readScope, controller.signal)
        } catch {
          if (controller.signal.aborted) return
          optionsError = 'Configuration choices could not be loaded. Existing approved sources can still be inspected or disabled.'
        }

        if (!active || controller.signal.aborted) return
        setLoaded({ key: loadKey, options, sources: sources.items, error: optionsError })
        setSelectedSourceId(previous =>
          sources.items.some(item => item.sourceId === previous)
            ? previous
            : sources.items[0]?.sourceId ?? null)
      } catch {
        if (!active || controller.signal.aborted) return
        setLoaded({
          key: loadKey,
          options: fallbackOptions,
          sources: [],
          error: 'Synchronization sources could not be loaded. Your application-user management authority may have changed.',
        })
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [canManage, loadKey, readScope, scope.target.id, scope.target.kind])

  useEffect(() => {
    if (!canManage || !selectedSource || !detailKey) {
      return
    }

    const controller = new AbortController()
    let active = true

    void Promise.all([
      getApplicationUserSyncHealth(readScope, selectedSource.sourceId, controller.signal),
      getApplicationUserSyncRuns(readScope, selectedSource.sourceId, controller.signal),
      getApplicationUserSyncSourceHistory(readScope, selectedSource.sourceId, controller.signal),
    ]).then(([health, runs, history]) => {
      if (!active || controller.signal.aborted) return
      setDetail({ key: detailKey, health, runs, history, error: null })
    }).catch(() => {
      if (!active || controller.signal.aborted) return
      setDetail({
        key: detailKey,
        health: {
          targetKind: scope.target.kind,
          targetId: scope.target.id,
          sourceId: selectedSource.sourceId,
          configurationStatus: selectedSource.configurationStatus,
          currentVersionNumber: selectedSource.currentVersionNumber,
          sourceConcurrencyToken: selectedSource.concurrencyToken,
          runStatus: 'NeverRun',
          lastStartedAtUtc: null,
          lastCompletedAtUtc: null,
          lastSucceededAtUtc: null,
          currentPrincipalCount: 0,
          failureStatusCode: null,
          failureCode: null,
          failureMessage: null,
        },
        runs: {
          targetKind: scope.target.kind,
          targetId: scope.target.id,
          sourceId: selectedSource.sourceId,
          items: [],
        },
        history: {
          targetKind: scope.target.kind,
          targetId: scope.target.id,
          sourceId: selectedSource.sourceId,
          items: [],
          nextBeforeVersion: null,
        },
        error: 'Synchronization health and history could not be loaded.',
      })
    })

    return () => {
      active = false
      controller.abort()
    }
  }, [canManage, detailKey, readScope, scope.target.id, scope.target.kind, selectedSource])

  const selectedConnection = useMemo(() => {
    if (!current || !configureDraft) return null
    return current.options.connections.find(option =>
      connectionKey(option.connectionId, option.connectionVersionId) === configureDraft.connectionKey) ?? null
  }, [configureDraft, current])

  if (!canManage) return null

  const reload = () => {
    setActionMessage(null)
    setActionError(null)
    setLocalRevision(value => value + 1)
  }

  const openConfigure = () => {
    if (!current) return
    setActionMessage(null)
    setActionError(null)
    setConfigureDraft({
      authorityId: selectedSource?.identityProviderId ?? '',
      connectionKey: selectedSource
        ? connectionKey(selectedSource.version.connectionId, selectedSource.version.connectionVersionId)
        : '',
      roleId: selectedSource?.version.initialRoleId ?? '',
      reason: '',
    })
  }

  const configurationUnavailable = !current ||
    current.options.authorities.length === 0 ||
    current.options.connections.length === 0 ||
    current.options.roles.length === 0

  const submitConfiguration = async () => {
    if (!current || !configureDraft || !validReason(configureDraft.reason) || !selectedConnection) return
    const authorityId = selectedSource?.identityProviderId ?? configureDraft.authorityId
    if (!authorityId) return
    const role = current.options.roles.find(option => option.roleId === configureDraft.roleId)
    if (!role) return

    setBusyAction('configure')
    setActionError(null)
    try {
      const sourceId = selectedSource?.sourceId ?? crypto.randomUUID()
      const result = await approveApplicationUserSyncSource(
        readScope,
        sourceId,
        {
          idempotencyKey: crypto.randomUUID(),
          expectedConcurrencyToken: selectedSource?.concurrencyToken ?? null,
          identityProviderId: authorityId,
          enterpriseApplicationId: current.options.enterpriseApplicationId,
          connectionId: selectedConnection.connectionId,
          connectionVersionId: selectedConnection.connectionVersionId,
          initialRoleId: role.roleId,
          reason: configureDraft.reason.trim(),
        },
      )
      setSelectedSourceId(result.sourceId)
      setConfigureDraft(null)
      setActionMessage(selectedSource ? 'Synchronization configuration updated.' : 'Synchronization source approved.')
      setLocalRevision(value => value + 1)
    } catch {
      setActionError('The synchronization source could not be approved. Refresh the current configuration and try again.')
    } finally {
      setBusyAction(null)
    }
  }

  const submitSync = async () => {
    if (!selectedSource || syncReason === null || !validReason(syncReason)) return
    setBusyAction('sync')
    setActionError(null)
    try {
      const result = await synchronizeApplicationUsers(
        readScope,
        selectedSource.sourceId,
        {
          idempotencyKey: crypto.randomUUID(),
          expectedSourceConcurrencyToken: selectedSource.concurrencyToken,
          reason: syncReason.trim(),
        },
      )
      setSyncReason(null)
      setActionMessage(
        `Synchronization completed: ${result.currentPrincipalCount} current application principal(s), ${result.createdMembershipCount} membership(s) created, ${result.removedMembershipCount} removed.`,
      )
      onDirectoryRefresh()
      setLocalRevision(value => value + 1)
    } catch {
      setActionError('Synchronization did not complete. Review source health and refresh before retrying.')
    } finally {
      setBusyAction(null)
    }
  }

  const submitDisable = async () => {
    if (!selectedSource || disableReason === null || !validReason(disableReason)) return
    setBusyAction('disable')
    setActionError(null)
    try {
      await disableApplicationUserSyncSource(
        readScope,
        selectedSource.sourceId,
        {
          idempotencyKey: crypto.randomUUID(),
          expectedConcurrencyToken: selectedSource.concurrencyToken,
          reason: disableReason.trim(),
        },
      )
      setDisableReason(null)
      setActionMessage('Synchronization source disabled. Existing application access was not revoked by the disable operation.')
      setLocalRevision(value => value + 1)
    } catch {
      setActionError('The synchronization source could not be disabled. Refresh and try again.')
    } finally {
      setBusyAction(null)
    }
  }

  return (
    <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }} aria-label="Enterprise Application synchronization">
      <Stack spacing={2.5}>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}
          sx={{ alignItems: { xs: 'stretch', md: 'flex-start' }, justifyContent: 'space-between' }}>
          <Box>
            <Typography variant="h5" component="h2">Enterprise Application synchronization</Typography>
            <Typography color="text.secondary" sx={{ mt: 0.75, maxWidth: 900 }}>
              Manage the approved Microsoft Entra Enterprise Application assignment source for Arty application users.
              Refresh reloads persisted Arty state; Sync Users contacts the approved Microsoft source and reconciles assignments.
            </Typography>
          </Box>
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            <ArtyActionButton intent="refresh" onClick={reload} disabled={busyAction !== null}
              tooltip="Reload persisted synchronization configuration, health, and history without contacting Microsoft.">
              Refresh sync status
            </ArtyActionButton>
            <ArtyActionButton intent="settings" onClick={openConfigure}
              disabled={configurationUnavailable || busyAction !== null}
              disabledReason={configurationUnavailable
                ? 'An enabled Entra authority, executable Microsoft Graph connection, and authorized Arty role are required.'
                : undefined}>
              {selectedSource ? 'Edit synchronization settings' : 'Configure synchronization'}
            </ArtyActionButton>
            {selectedSource && (
              <ArtyActionButton intent="sync" onClick={() => setSyncReason('')}
                loading={busyAction === 'sync'}
                disabled={busyAction !== null || selectedSource.configurationStatus !== 'Approved' ||
                  currentDetail?.health.runStatus === 'Running'}
                disabledReason={selectedSource.configurationStatus !== 'Approved'
                  ? 'Enable or approve the synchronization source before synchronizing.'
                  : currentDetail?.health.runStatus === 'Running'
                    ? 'A synchronization run is already active.'
                    : undefined}
                tooltip="Contact the approved Microsoft source and reconcile assigned Enterprise Application users into Arty.">
                Sync Users
              </ArtyActionButton>
            )}
          </Stack>
        </Stack>

        {current?.error && <Alert severity="error">{current.error}</Alert>}
        {!current && <Typography role="status">Loading synchronization configuration...</Typography>}
        {actionMessage && <Alert severity="success">{actionMessage}</Alert>}
        {actionError && <Alert severity="error">{actionError}</Alert>}

        {current && current.sources.length > 1 && (
          <TextField select label="Synchronization source" value={selectedSource?.sourceId ?? ''}
            onChange={event => setSelectedSourceId(event.target.value)} sx={{ maxWidth: 520 }}>
            {current.sources.map(source => (
              <MenuItem key={source.sourceId} value={source.sourceId}>
                {source.version.applicationName} Â· {source.version.initialRoleName} Â· version {source.currentVersionNumber}
              </MenuItem>
            ))}
          </TextField>
        )}

        {current && !current.error && current.sources.length === 0 && (
          <Alert severity="info">
            No approved Enterprise Application synchronization source exists for this target.
            Configure synchronization to select the enrolled Entra authority, executable Microsoft Graph connection,
            and initial Arty role used only when synchronization creates a new membership.
          </Alert>
        )}

        {selectedSource && (
          <>
            <Divider />
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
              <Chip label={selectedSource.configurationStatus}
                color={statusColor(selectedSource.configurationStatus)} />
              <Chip variant="outlined" label={selectedSource.version.applicationName} />
              <Chip variant="outlined" label={`Initial role: ${selectedSource.version.initialRoleName}`} />
              <Chip variant="outlined" label={`Configuration version ${selectedSource.currentVersionNumber}`} />
              {selectedSource.version.assignmentRequired &&
                <Chip variant="outlined" label="Enterprise App assignment required" />}
            </Stack>

            <Stack direction={{ xs: 'column', lg: 'row' }} spacing={2}>
              <Paper variant="outlined" sx={{ p: 2, flex: 1, minWidth: 0 }}>
                <Typography variant="h6" component="h3">Synchronization health</Typography>
                {!currentDetail && <Typography role="status" sx={{ mt: 1 }}>Loading synchronization health...</Typography>}
                {currentDetail?.error && <Alert severity="warning" sx={{ mt: 1 }}>{currentDetail.error}</Alert>}
                {currentDetail && (
                  <Stack spacing={1.25} sx={{ mt: 1.5 }}>
                    <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                      <Chip size="small" label={currentDetail.health.runStatus}
                        color={statusColor(currentDetail.health.runStatus)} />
                      <Chip size="small" variant="outlined"
                        label={`${currentDetail.health.currentPrincipalCount} current principal(s)`} />
                    </Stack>
                    <Typography>Last attempted sync: {formatDate(currentDetail.health.lastStartedAtUtc)}</Typography>
                    <Typography>Last successful sync: {formatDate(currentDetail.health.lastSucceededAtUtc)}</Typography>
                    <Typography color="text.secondary">
                      Last verified Enterprise Application preview: {formatDate(selectedSource.version.assignmentPreviewCompletedAtUtc)}
                    </Typography>
                    {currentDetail.health.failureMessage && (
                      <Alert severity="error">
                        {currentDetail.health.failureMessage}
                      </Alert>
                    )}
                  </Stack>
                )}
              </Paper>

              <Paper variant="outlined" sx={{ p: 2, flex: 1, minWidth: 0 }}>
                <Typography variant="h6" component="h3">Approved configuration</Typography>
                <Stack spacing={1.25} sx={{ mt: 1.5 }}>
                  <Typography>Enterprise application: {selectedSource.version.applicationName}</Typography>
                  <Typography>
                    Microsoft Graph connection: {
                      current?.options.connections.find(option =>
                        option.connectionId === selectedSource.version.connectionId &&
                        option.connectionVersionId === selectedSource.version.connectionVersionId)?.displayName
                        ?? 'Approved connection version'
                    }
                  </Typography>
                  <Typography>Initial Arty role: {selectedSource.version.initialRoleName}</Typography>
                  <Typography color="text.secondary">
                    The initial role is applied only when this source creates a new target membership.
                    Microsoft application roles remain provenance and do not become Arty permissions.
                  </Typography>
                  <Typography color="text.secondary">Last configuration change: {formatDate(selectedSource.version.createdAtUtc)}</Typography>
                </Stack>
              </Paper>
            </Stack>

            <Accordion disableGutters variant="outlined">
              <AccordionSummary expandIcon={<ExpandMoreRoundedIcon />}>
                <Typography sx={{ fontWeight: 700 }}>Synchronization run history</Typography>
              </AccordionSummary>
              <AccordionDetails>
                {!currentDetail?.runs.items.length
                  ? <Typography color="text.secondary">No synchronization runs have been recorded.</Typography>
                  : <TableContainer sx={{ overflowX: 'auto' }}>
                    <Table size="small" sx={{ minWidth: 900 }}>
                      <TableHead>
                        <TableRow>
                          <TableCell>Status</TableCell>
                          <TableCell>Started</TableCell>
                          <TableCell>Observed</TableCell>
                          <TableCell>Current</TableCell>
                          <TableCell>Users created</TableCell>
                          <TableCell>Memberships created</TableCell>
                          <TableCell>Memberships removed</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {currentDetail.runs.items.map(run => (
                          <TableRow key={run.runId}>
                            <TableCell><Chip size="small" label={run.status} color={statusColor(run.status)} /></TableCell>
                            <TableCell>{formatDate(run.startedAtUtc)}</TableCell>
                            <TableCell>{run.observedUserCount}</TableCell>
                            <TableCell>{run.currentPrincipalCount}</TableCell>
                            <TableCell>{run.createdUserCount}</TableCell>
                            <TableCell>{run.createdMembershipCount}</TableCell>
                            <TableCell>{run.removedMembershipCount}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>}
              </AccordionDetails>
            </Accordion>

            <Accordion disableGutters variant="outlined">
              <AccordionSummary expandIcon={<ExpandMoreRoundedIcon />}>
                <Typography sx={{ fontWeight: 700 }}>Configuration history</Typography>
              </AccordionSummary>
              <AccordionDetails>
                {!currentDetail?.history.items.length
                  ? <Typography color="text.secondary">Configuration history is unavailable.</Typography>
                  : <TableContainer sx={{ overflowX: 'auto' }}>
                    <Table size="small" sx={{ minWidth: 800 }}>
                      <TableHead>
                        <TableRow>
                          <TableCell>Version</TableCell>
                          <TableCell>Status</TableCell>
                          <TableCell>Initial role</TableCell>
                          <TableCell>Changed</TableCell>
                          <TableCell>Reason</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {currentDetail.history.items.map(version => (
                          <TableRow key={version.id}>
                            <TableCell>{version.versionNumber}</TableCell>
                            <TableCell>{version.isEnabled ? 'Approved' : 'Disabled'}</TableCell>
                            <TableCell>{version.initialRoleName}</TableCell>
                            <TableCell>{formatDate(version.createdAtUtc)}</TableCell>
                            <TableCell sx={{ maxWidth: 420, whiteSpace: 'normal' }}>{version.reason}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>}
              </AccordionDetails>
            </Accordion>

            {selectedSource.configurationStatus === 'Approved' && (
              <Box>
                <ArtyActionButton intent="warning" variant="outlined" onClick={() => setDisableReason('')}
                  disabled={busyAction !== null}>
                  Disable synchronization source
                </ArtyActionButton>
              </Box>
            )}
          </>
        )}
      </Stack>

      <Dialog open={configureDraft !== null} onClose={() => busyAction ? undefined : setConfigureDraft(null)}
        fullWidth maxWidth="sm">
        <DialogTitle>{selectedSource ? 'Edit synchronization settings' : 'Configure Enterprise Application synchronization'}</DialogTitle>
        <DialogContent>
          {configureDraft && current && (
            <Stack spacing={2} sx={{ pt: 1 }}>
              <TextField label="Enterprise application" value={current.options.enterpriseApplicationName}
                slotProps={{ input: { readOnly: true } }} />
              <TextField select label="Identity authority" value={configureDraft.authorityId}
                disabled={Boolean(selectedSource)}
                onChange={event => setConfigureDraft({ ...configureDraft, authorityId: event.target.value })}>
                {current.options.authorities.map(option => (
                  <MenuItem key={option.identityProviderId} value={option.identityProviderId}>{option.displayName}</MenuItem>
                ))}
              </TextField>
              <TextField select label="Microsoft Graph connection" value={configureDraft.connectionKey}
                onChange={event => setConfigureDraft({ ...configureDraft, connectionKey: event.target.value })}>
                {current.options.connections.map(option => (
                  <MenuItem key={connectionKey(option.connectionId, option.connectionVersionId)}
                    value={connectionKey(option.connectionId, option.connectionVersionId)}>
                    {option.displayName}
                  </MenuItem>
                ))}
              </TextField>
              <TextField select label="Initial Arty role" value={configureDraft.roleId}
                onChange={event => setConfigureDraft({ ...configureDraft, roleId: event.target.value })}>
                {current.options.roles.map(option => (
                  <MenuItem key={option.roleId} value={option.roleId}>
                    {option.displayName}{option.description ? ` â€” ${option.description}` : ''}
                  </MenuItem>
                ))}
              </TextField>
              <Alert severity="info">
                This role is used only if synchronization creates a new membership. Existing/manual memberships and role changes are preserved.
              </Alert>
              <TextField label="Reason for configuration change" multiline minRows={3}
                value={configureDraft.reason} slotProps={{ htmlInput: { maxLength: 400 } }}
                error={configureDraft.reason.length > 0 && !validReason(configureDraft.reason)}
                helperText="Required. 1â€“400 characters."
                onChange={event => setConfigureDraft({ ...configureDraft, reason: event.target.value })} />
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <ArtyActionButton intent="cancel" onClick={() => setConfigureDraft(null)}
            disabled={busyAction !== null}>Cancel</ArtyActionButton>
          <ArtyActionButton intent="save" onClick={() => void submitConfiguration()}
            loading={busyAction === 'configure'}
            disabled={!configureDraft || !configureDraft.authorityId || !selectedConnection ||
              !configureDraft.roleId || !validReason(configureDraft.reason) || busyAction !== null}>
            Approve source
          </ArtyActionButton>
        </DialogActions>
      </Dialog>

      <Dialog open={syncReason !== null} onClose={() => busyAction ? undefined : setSyncReason(null)}
        fullWidth maxWidth="sm">
        <DialogTitle>Synchronize application users</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Alert severity="info">
              Sync Users contacts the approved Microsoft Enterprise Application source and reconciles direct assignments and supported direct group membership into canonical Arty application access.
            </Alert>
            <TextField label="Reason for synchronization" multiline minRows={3}
              value={syncReason ?? ''} slotProps={{ htmlInput: { maxLength: 400 } }}
              error={syncReason !== null && syncReason.length > 0 && !validReason(syncReason)}
              helperText="Required. 1â€“400 characters."
              onChange={event => setSyncReason(event.target.value)} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <ArtyActionButton intent="cancel" onClick={() => setSyncReason(null)}
            disabled={busyAction !== null}>Cancel</ArtyActionButton>
          <ArtyActionButton intent="sync" aria-label="Confirm Sync Users" onClick={() => void submitSync()}
            loading={busyAction === 'sync'}
            disabled={syncReason === null || !validReason(syncReason) || busyAction !== null}>
            Sync Users
          </ArtyActionButton>
        </DialogActions>
      </Dialog>

      <Dialog open={disableReason !== null} onClose={() => busyAction ? undefined : setDisableReason(null)}
        fullWidth maxWidth="sm">
        <DialogTitle>Disable synchronization source</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Alert severity="warning">
              Disabling the source stops future synchronization. This operation does not revoke existing memberships by itself.
            </Alert>
            <TextField label="Reason for disabling synchronization" multiline minRows={3}
              value={disableReason ?? ''} slotProps={{ htmlInput: { maxLength: 400 } }}
              error={disableReason !== null && disableReason.length > 0 && !validReason(disableReason)}
              helperText="Required. 1â€“400 characters."
              onChange={event => setDisableReason(event.target.value)} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <ArtyActionButton intent="cancel" onClick={() => setDisableReason(null)}
            disabled={busyAction !== null}>Cancel</ArtyActionButton>
          <ArtyActionButton intent="warning" onClick={() => void submitDisable()}
            loading={busyAction === 'disable'}
            disabled={disableReason === null || !validReason(disableReason) || busyAction !== null}>
            Disable source
          </ArtyActionButton>
        </DialogActions>
      </Dialog>
    </Paper>
  )
}
