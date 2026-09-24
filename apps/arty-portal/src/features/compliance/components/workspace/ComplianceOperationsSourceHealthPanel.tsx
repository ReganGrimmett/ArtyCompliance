import { useEffect, useId, useRef, useState } from 'react'
import {
  Alert, Box, Chip, Dialog, DialogActions, DialogContent, DialogTitle,
  Paper, Skeleton, Stack, Typography,
} from '@mui/material'
import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import SettingHelp from '../../../../components/settings/SettingHelp'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { useComplianceOperationsRead } from '../../hooks/useComplianceOperationsRead'
import { canComplianceOperation } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import {
  complianceWorkspaceRuntimeStamp, getComplianceWorkspaceSourceHealth, syncComplianceWorkspaceSource,
  type ComplianceWorkspaceSource, type ComplianceWorkspaceSyncResult,
} from '../../../../services/api/complianceOperationsWorkspaceRuntime'
import {
  complianceSyncIntentKey, readComplianceSyncIntent, retainComplianceSyncIntent, completeComplianceSyncIntent,
} from '../../models/complianceOperationsSyncIntent'
import {
  complianceDateLabel, complianceSourceLabel, complianceSourceStatusLabel,
} from '../../models/complianceOperationsWorkspaceGuiModel'
import { requestComplianceWorkspaceRefresh } from '../../models/complianceOperationsWorkspaceEvents'
import {
  complianceCapabilityLimitationPresentation,
  complianceSourceFailurePresentation,
} from '../../models/complianceSourceOperationalPresentation'

const sourceHelp = {
  name: 'Source collection and freshness',
  description: 'Refresh reads data already stored in Arty. Sync contacts the configured external inventory source.',
  controls: 'Source health, collection timestamps, configured reconciliation cadence and explicit Manual Sync.',
  scope: 'The active target organization and its existing approved source connection.',
  expectedBehavior: 'Scheduled reconciliation remains server-owned. A manual request is attributed to the current actor and is idempotent.',
  example: 'Refresh to inspect the latest recorded Intune state; choose Sync and confirm to request new collection.',
  consequence: 'Closing this view does not cancel a job already dispatched. An uncertain request retains its original retry identity.',
}
const statusColor = (status: string): 'success' | 'warning' | 'error' | 'info' | 'default' =>
  status === 'Healthy' ? 'success' : status === 'Failed' ? 'error' :
    status === 'Stale' ? 'warning' : status === 'Syncing' ? 'info' : 'default'

function SourceHealthPanel() {
  const runtime = useComplianceWorkspace()
  const dialogTitleId = useId()
  const canRead = Boolean(runtime.scope && canComplianceOperation(runtime.access, runtime.scope, P.sourcesViewHealth))
  const query = useComplianceOperationsRead(runtime.readScope, runtime.stamp,
    getComplianceWorkspaceSourceHealth, canRead, runtime.refreshVersion)
  const [selected, setSelected] = useState<ComplianceWorkspaceSource | null>(null)
  const [isRetry, setIsRetry] = useState(false)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const [result, setResult] = useState<ComplianceWorkspaceSyncResult | null>(null)
  const [failed, setFailed] = useState(false)
  const inFlight = useRef(false)
  const abort = useRef<AbortController | null>(null)

  useEffect(() => () => { abort.current?.abort() }, [])
  if (!canRead || !runtime.scope) return null
  const scope = runtime.scope
  const access = runtime.access
  const canSync = Boolean(access && query.data?.canSync &&
    canComplianceOperation(access, scope, P.sourcesSync))
  const technical = canComplianceOperation(access, scope, P.sourcesViewTechnical)

  const selectSource = (source: ComplianceWorkspaceSource) => {
    if (!access || !canSync || !source.isConfigured || source.status === 'Syncing' || inFlight.current) return
    try {
      const key = complianceSyncIntentKey(access.userId, scope, source.sourceKey)
      const retained = readComplianceSyncIntent(window.sessionStorage, key)
      setIsRetry(retained !== null)
      setSelected(source)
      setMessage(null)
    } catch {
      setFailed(true)
      setMessage('Browser request storage is unavailable or invalid. No synchronization was started.')
    }
  }

  const synchronize = async () => {
    if (!selected || !access || !canSync || inFlight.current) return
    const source = selected
    const issuedStamp = runtime.stamp
    if (!issuedStamp || complianceWorkspaceRuntimeStamp(runtime.readScope()) !== issuedStamp) return
    const controller = new AbortController()
    abort.current = controller
    inFlight.current = true
    setBusy(true)
    setMessage(null)
    setResult(null)
    setFailed(false)
    let dispatched = false
    const stillCurrent = () => !controller.signal.aborted &&
      complianceWorkspaceRuntimeStamp(runtime.readScope()) === issuedStamp
    try {
      const key = complianceSyncIntentKey(access.userId, scope, source.sourceKey)
      const intent = retainComplianceSyncIntent(window.sessionStorage, key,
        () => crypto.randomUUID(), new Date().toISOString())
      dispatched = true
      const receipt = await syncComplianceWorkspaceSource(runtime.readScope,
        source.sourceKey, intent.idempotencyKey, controller.signal)
      if (!stillCurrent()) return
      setResult(receipt)
      const succeeded = receipt.result.runs.every(run => run.status === 'Succeeded')
      if (succeeded) {
        completeComplianceSyncIntent(window.sessionStorage, key, intent)
        setMessage(receipt.result.runs.every(run => run.wasReplay)
          ? 'The original synchronization receipt was returned. No duplicate request was created.'
          : 'Synchronization completed. Updating all Compliance Operations views.')
      } else {
        setFailed(true)
        setMessage('The source returned a non-success receipt. Review source health; the request identity has been retained.')
      }
      setSelected(null)

      /*
       * STEP240OBR33CR3E_SYNC_FANOUT
       *
       * Successful external collection updates multiple persisted
       * Compliance Operations projections. Publish one target-scoped
       * invalidation so every mounted workspace and every other open
       * Arty tab for this target reloads from canonical server state.
       *
       * A failed/uncertain sync still refreshes only source health.
       */
      if (succeeded) {
        requestComplianceWorkspaceRefresh(
          scope.target.kind,
          scope.target.id,
          {
            reason:
              'source-sync',

            sourceKey:
              source.sourceKey,
          },
        )
      }
      else {
        runtime.refresh()
      }
    } catch (caught) {
      if (!stillCurrent()) return
      const failure =
        complianceSourceFailurePresentation(
          caught,
          dispatched,
        )
      setFailed(true)
      setMessage(failure.message)
      setSelected(null)
      runtime.refresh()
    } finally {
      inFlight.current = false
      if (stillCurrent()) setBusy(false)
    }
  }

  return (
    <Stack spacing={2} aria-label="Source health and synchronization" aria-busy={query.loading || busy}>
      <Stack direction="row" spacing={1} useFlexGap
        sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
        <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
          <Typography variant="h6" component="h2" sx={{ fontWeight: 750 }}>Source health</Typography>
          <SettingHelp metadata={sourceHelp} />
        </Stack>
        <ArtyActionButton intent="refresh" onClick={runtime.refresh} loading={query.loading}
          tooltip="Reload persisted Arty source health without contacting Microsoft.">
          Refresh source health
        </ArtyActionButton>
      </Stack>
      <Typography variant="body2" color="text.secondary">
        Refresh reads persisted data. Sync requests external collection. The server runs scheduled reconciliation using each source's configured cadence.
      </Typography>
      {query.error && <Alert severity="error">{query.error}</Alert>}
      {message && <Alert severity={failed ? 'warning' : 'success'} role="status">{message}</Alert>}
      {query.loading && !query.data && <Skeleton variant="rounded" height={150} />}
      {query.data?.items.length === 0 && <Alert severity="info">No visible source configuration is available for this target.</Alert>}
      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', xl: 'repeat(2, minmax(0, 1fr))' }, gap: 2 }}>
        {query.data?.items.map(source => (
          <Paper key={source.sourceKey} variant="outlined" sx={{ p: 2, minWidth: 0 }}>
            <Stack spacing={1.5}>
              <Stack direction="row" spacing={1} useFlexGap
                sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
                <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 700 }}>
                  {complianceSourceLabel(source.sourceKey)}
                </Typography>
                <Chip label={complianceSourceStatusLabel(source.status)} color={statusColor(source.status)} variant="outlined" />
              </Stack>
              <Box component="dl" sx={{ m: 0, display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'minmax(130px, 1fr) 2fr' },
                columnGap: 2, rowGap: 0.5, '& dt': { fontWeight: 650 }, '& dd': { m: 0, overflowWrap: 'anywhere' } }}>
                <Typography component="dt" variant="body2">Last successful sync</Typography>
                <Typography component="dd" variant="body2">{complianceDateLabel(source.lastSuccessfulSyncAtUtc)}</Typography>
                <Typography component="dt" variant="body2">Last attempted sync</Typography>
                <Typography component="dd" variant="body2">{complianceDateLabel(source.lastAttemptAtUtc)}</Typography>
                <Typography component="dt" variant="body2">Next planned reconciliation</Typography>
                <Typography component="dd" variant="body2">{source.isConfigured
                  ? source.isReconciliationDue ? 'Due; awaiting the server worker' : complianceDateLabel(source.nextReconciliationAtUtc)
                  : 'Not scheduled'}</Typography>
                <Typography component="dt" variant="body2">Configured cadence</Typography>
                <Typography component="dd" variant="body2">{source.reconciliationEveryHours} hours</Typography>
                <Typography component="dt" variant="body2">Stale after</Typography>
                <Typography component="dd" variant="body2">{source.effectiveStaleAfterHours} hours</Typography>
              </Box>
              {source.status === 'Failed' && <Alert severity="warning">
                The last valid inventory is retained. Scheduled recovery follows the existing server backoff policy.
                {' '}Last failure: {complianceDateLabel(source.lastFailureAtUtc)}.
              </Alert>}
              {source.capabilityLimitationCodes.length > 0 && <Alert severity="info">
                <Stack spacing={0.75}>
                  {source.capabilityLimitationCodes.map(code => {
                    const capability =
                      complianceCapabilityLimitationPresentation(
                        code,
                      )

                    return (
                      <Box key={code}>
                        <Typography component="div" variant="body2" sx={{ fontWeight: 700 }}>
                          {capability.title}
                        </Typography>
                        <Typography component="div" variant="body2">
                          {capability.detail}
                        </Typography>
                        {technical && (
                          <Typography component="div" variant="caption" sx={{ overflowWrap: 'anywhere', mt: 0.25 }}>
                            Technical code: {code}
                          </Typography>
                        )}
                      </Box>
                    )
                  })}
                </Stack>
              </Alert>}
              {!source.isConfigured && <Typography variant="body2" color="text.secondary">
                Configure an approved connection in Data Sources before requesting collection.
              </Typography>}
              {canSync && <Box>
                <ArtyActionButton intent="sync"
                  aria-label={`Sync ${complianceSourceLabel(source.sourceKey)}`}
                  disabled={!source.isConfigured || source.status === 'Syncing' || busy || query.loading}
                  disabledReason={!source.isConfigured ? 'No approved connection is configured.' :
                    source.status === 'Syncing' ? 'A source synchronization is already running.' :
                    busy ? 'Wait for the current request to resolve.' : query.loading ? 'Source status is refreshing.' : undefined}
                  onClick={() => selectSource(source)}>
                  Sync
                </ArtyActionButton>
              </Box>}
            </Stack>
          </Paper>
        ))}
      </Box>
      {query.data && <Typography variant="body2" color="text.secondary">
        Health evaluated: {complianceDateLabel(query.data.evaluatedAtUtc)}. Planned reconciliation time is not a guarantee of worker start time.
      </Typography>}
      {result && <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography sx={{ fontWeight: 700 }}>Last request result</Typography>
        {result.result.runs.map(run => <Typography key={run.syncRunId} variant="body2">
          {run.scopeKey}: {run.status}{run.wasReplay ? ' (original receipt)' : ''}
        </Typography>)}
      </Paper>}
      <Dialog open={selected !== null} onClose={() => { if (!busy) setSelected(null) }}
        maxWidth="sm" fullWidth aria-labelledby={dialogTitleId}>
        <DialogTitle id={dialogTitleId}>{isRetry ? 'Retry the retained request' : 'Confirm external synchronization'}</DialogTitle>
        <DialogContent dividers>
          <Typography>{selected && complianceSourceLabel(selected.sourceKey)} will collect inventory for {access?.targetName}.</Typography>
          <Typography sx={{ mt: 1 }}>{isRetry
            ? 'The existing idempotency key will be reused. No new request identity will be generated.'
            : 'This is not a page refresh. Authorized external collection may update inventory observations and create governed Change Reviews.'}</Typography>
          <Typography sx={{ mt: 1 }}>Closing a view does not cancel a job already dispatched to the server.</Typography>
        </DialogContent>
        <DialogActions>
          <ArtyActionButton intent="cancel" disabled={busy} onClick={() => setSelected(null)}>Cancel</ArtyActionButton>
          <ArtyActionButton intent="sync" loading={busy} disabled={!canSync}
            onClick={() => { void synchronize() }}>{isRetry ? 'Retry same request' : 'Start Sync'}</ArtyActionButton>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}

export default function ComplianceOperationsSourceHealthPanel() {
  const { stamp } = useComplianceWorkspace()
  return stamp ? <SourceHealthPanel key={stamp} /> : null
}
