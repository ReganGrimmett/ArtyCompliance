import { useCallback, useState } from 'react'
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { cancelRun, continueRun, readRun, readRunEvidence, readRuns, type ArtimationRun, type RunAdmission, type RunContinuationBody, type RunEvidence } from '../../services/api/artimationRuns'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationCollectAction from './ArtimationCollectAction'
import ArtimationRunOperationalStatePanel from './ArtimationRunOperationalStatePanel'
import { friendlyCloudLabel, friendlyRunnerLabel, friendlyRunState } from './artimationDisplayLabels'
const terminal = (state: string) => ['Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(state)
const activeRun = (run: ArtimationRun) => !terminal(run.state)
const evidencePending = (data: { result: RunEvidence | null }) => data.result === null || data.result.completedOutputCount < data.result.outputCount
const date = (value: string | null) => value ? new Date(value).toLocaleString() : 'Not recorded'
export default function ArtimationRunsPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <Runs key={stamp} />
}
const activeRunsPage = (data: { items: ArtimationRun[] }) => data.items.some(activeRun)
function Runs() {
  const session = useArtySession(); const canArtifact = Boolean(session.context?.permissions.includes(P.artifactView)); const canRecipes = canArtifact && Boolean(session.context?.permissions.includes(P.artimationAutomationView)); const canEvidence = canArtifact && Boolean(session.context?.permissions.includes(P.artimationEvidenceView))
  const [skip, setSkip] = useState(0); const [state, setState] = useState(''); const [runner, setRunner] = useState(''); const [filter, setFilter] = useState({ state: '', runner: '' })
  const loader = useCallback((target: string, signal: AbortSignal) => readRuns(target, signal, skip, filter.state, filter.runner), [skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter]), { intervalMs: 5000, while: activeRunsPage })
  return <Stack spacing={2}><Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', justifyContent: 'space-between', gap: 2 }}><Typography variant="h6">Runs</Typography><ArtimationCollectAction label="+ Run Collection" /></Stack>
    <Stack component="form" direction={{ xs: 'column', md: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter({ state: state.trim(), runner: runner.trim() }) }}>
      <TextField select label="Status" value={state} onChange={event => setState(event.target.value)} sx={{ minWidth: 190 }}><MenuItem value="">All statuses</MenuItem>{['Queued', 'Running', 'ReviewPending', 'Succeeded', 'Failed', 'TimedOut', 'Cancelled'].map(value => <MenuItem key={value} value={value}>{friendlyRunState(value)}</MenuItem>)}</TextField>
      <TextField select label="Collection method" value={runner} onChange={event => setRunner(event.target.value)} sx={{ minWidth: 190 }}><MenuItem value="">All methods</MenuItem><MenuItem value="Web">Secure browser</MenuItem><MenuItem value="Windows">Managed script</MenuItem></TextField>
      <Button type="submit">Apply filters</Button><Button onClick={read.reload}>Refresh runs</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No runs match this workspace and filter.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent><Typography variant="h6" component={Link} to={`${artimationRoot}/runs/${item.id}`} sx={{ overflowWrap: 'anywhere' }}>{canArtifact && item.operationalSummary?.artifactName ? item.operationalSummary.artifactName : `${friendlyRunnerLabel(item.runnerType)} collection`} · {friendlyRunState(item.state)}</Typography>
      <Typography>{friendlyRunnerLabel(item.runnerType)} · {friendlyCloudLabel(item.cloudEnvironment)} · Attempt {item.attemptCount} of {item.maxAttempts}</Typography><Typography variant="body2">Organization: {session.context!.targetOrganizationName}</Typography><Typography color="text.secondary">Requested: {date(item.queuedAtUtc)} · Started: {date(item.startedAtUtc)} · Finished: {date(item.completedAtUtc)}</Typography>
      {item.operationalSummary && <Stack spacing={.5} sx={{ mt: 1, overflowWrap: 'anywhere' }}><Typography variant="body2">Artifact: {canArtifact && item.operationalSummary.artifactName ? item.operationalSummary.artifactName : 'Configured Artifact'}</Typography><Typography variant="body2">Automation: {canRecipes && item.operationalSummary.recipeName ? `${item.operationalSummary.recipeName}${item.operationalSummary.recipeVersionNumber ? ` · Version ${item.operationalSummary.recipeVersionNumber}` : ''}` : 'Saved workflow'}</Typography><Typography variant="body2">Progress: {item.operationalSummary.settledNodeCount} of {item.operationalSummary.nodeCount} workflow steps completed{item.operationalSummary.runningNodeCount ? ` · ${item.operationalSummary.runningNodeCount} in progress` : ''}</Typography>
      {canEvidence && item.operationalSummary.evidenceState && <Typography variant="body2">Evidence: {item.operationalSummary.completedOutputCount} of {item.operationalSummary.outputCount} outputs processed · {item.operationalSummary.evidenceState}</Typography>}
      {canArtifact && item.operationalSummary.originArtifactId && <Button component={Link} to={`/artifacts/${encodeURIComponent(item.operationalSummary.originArtifactId)}?tab=automation`} sx={{ alignSelf: 'flex-start', color: 'primary.dark' }}>Open Artifact Automation</Button>}</Stack>}
      {item.cancellationRequested && <Typography>Cancellation requested</Typography>}</CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} runs</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}
export function ArtimationRunDetailPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session); const { runId = '' } = useParams()
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <RunDetail key={`${stamp}:${runId}`} id={runId} />
}
export function ArtimationArtifactRunDetail({ runId, artifactId, onContinuation }: { runId: string; artifactId: string; onContinuation?: (id: string) => void }) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <RunDetail key={`${stamp}:${runId}:${artifactId}`} id={runId} artifactId={artifactId} onContinuation={onContinuation} />
}
function RunDetail({ id, artifactId, onContinuation }: { id: string; artifactId?: string; onContinuation?: (id: string) => void }) {
  const loader = useCallback(async (target: string, signal: AbortSignal) => {
    const result = await readRun(target, id, signal)
    if (artifactId && result.originArtifactId !== artifactId) throw new Error('Unexpected originating Artifact.')
    return result
  }, [id, artifactId])
  const read = useArtimationRead(loader, true, id, { intervalMs: 5000, while: activeRun })
  return <Stack spacing={2}>{!artifactId && <Button component={Link} to={`${artimationRoot}/runs`}>Back to Runs</Button>}<AuthoringReadState {...read} />
    {read.data && <><Typography role="status" variant="body2" color="text.secondary">
      {read.error ? 'Live updates unavailable. Showing the last verified run state.' : activeRun(read.data) ? 'Live execution state refreshes automatically every 5 seconds.' : 'Execution settled; automatic refresh stopped.'}
      {read.updatedAt && ` Last verified: ${new Date(read.updatedAt).toLocaleTimeString()}`}
    </Typography><RunBody key={read.data.id} run={read.data} verified={!read.error} reload={read.reload} onContinuation={onContinuation} /></>}</Stack>
}
function RunBody({ run, verified, reload, onContinuation }: { run: ArtimationRun; verified: boolean; reload: () => void; onContinuation?: (id: string) => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId; const permissions = session.context!.permissions
  const [operation, setOperation] = useState<'retry' | 'rerun' | 'cancel' | null>(null)
  const [pending, setPending] = useState<{ operation: 'retry' | 'rerun'; body: RunContinuationBody } | null>(null); const [receipt, setReceipt] = useState<RunAdmission | null>(null)
  const mutation = useAuthoringMutation()
  const evidenceLoader = useCallback(async (owner: string, signal: AbortSignal) => ({ result: await readRunEvidence(owner, run.id, signal,
    { assessmentId: run.assessmentId, originArtifactId: run.originArtifactId }) }), [run.id, run.assessmentId, run.originArtifactId])
  const evidenceEligible = Boolean(run.assessmentId || run.originArtifactId) && permissions.includes(P.artimationEvidenceView)
  const evidence = useArtimationRead(evidenceLoader, evidenceEligible && run.state === 'Succeeded', `${run.id}:${run.state}`, {
    intervalMs: 5000, while: evidencePending,
  })
  const materialization = evidence.data?.result ?? null
  const continuation = canCollectArtimation(permissions)
  const submit = () => void mutation.run(async signal => {
    if (!operation || !verified) return
    if (operation === 'cancel') { const result = await cancelRun(target, run.id, run.concurrencyToken, signal); if (!signal.aborted && (result.cancellationRequested || terminal(result.state))) { setOperation(null); reload() } return }
    const original = pending ?? { operation, body: { expectedConcurrencyToken: run.concurrencyToken, idempotencyKey: crypto.randomUUID() } }; setPending(original)
    const result = await continueRun(target, run, original.operation, original.body, signal)
    if (!signal.aborted) { setReceipt(result); setPending(null); setOperation(null); onContinuation?.(result.job.id) }
  })
  const canAudit = permissions.includes(P.artimationAuditView)
  return <Stack spacing={3}><Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h5">{permissions.includes(P.artifactView) && run.operationalSummary?.artifactName ? run.operationalSummary.artifactName : `${friendlyRunnerLabel(run.runnerType)} collection`} · {friendlyRunState(run.state)}</Typography>
    <Typography>{friendlyRunnerLabel(run.runnerType)} · {friendlyCloudLabel(run.cloudEnvironment)} · Attempt {run.attemptCount} of {run.maxAttempts}</Typography>
    <Typography>Collection scope: {run.assessmentId ? 'Selected Assessment' : 'Organization collection'}</Typography>
    {run.originArtifactId && permissions.includes(P.artifactView) && <Button component={Link} to={`/artifacts/${encodeURIComponent(run.originArtifactId)}?tab=automation`}>Open originating Artifact Automation</Button>}
    <Typography>Requested: {date(run.queuedAtUtc)}</Typography><Typography>Started: {date(run.startedAtUtc)}</Typography><Typography>Finished: {date(run.completedAtUtc)}</Typography>
    {run.nextAttemptAtUtc && <Typography>Next attempt: {date(run.nextAttemptAtUtc)}</Typography>}
    {run.cancellationRequested && <Alert severity="info">Cancellation requested. Current status remains {friendlyRunState(run.state)} until ARTY records the final result.</Alert>}
    {run.state === 'ReviewPending' && <Alert severity="warning">This execution requires governed human review before evidence can be treated as accepted.</Alert>}
    {canAudit && <Accordion disableGutters><AccordionSummary><Typography sx={{ fontWeight: 700 }}>Technical details</Typography></AccordionSummary><AccordionDetails><Stack spacing={.5}>{([['Run', run.id], ['Execution', run.executionId], ['Correlation', run.correlationId], ['Target Organization', run.targetOrganizationId], ['Assessment', run.assessmentId ?? 'Organization collection'], ['Execution binding', run.executionBindingId], ['Timeout', `${run.timeoutSeconds} seconds`]] as const).map(([label, value]) => <Typography variant="body2" key={label} sx={{ overflowWrap: 'anywhere' }}>{label}: {value}</Typography>)}</Stack></AccordionDetails></Accordion>}
    <Stack direction="row" useFlexGap sx={{ gap: 1, flexWrap: 'wrap' }}><Button disabled={mutation.busy || Boolean(pending)} onClick={reload}>Refresh run</Button>
      {!receipt && !pending && continuation && ['Failed', 'TimedOut'].includes(run.state) && permissions.includes(P.artimationRunsRetry) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('retry')}>Retry</Button>}
      {!receipt && !pending && continuation && terminal(run.state) && permissions.includes(P.artimationRunsRerun) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('rerun')}>Re-run</Button>}
      {!pending && !terminal(run.state) && !run.cancellationRequested && permissions.includes(P.artimationRunsCancel) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('cancel')}>Cancel run</Button>}
      {pending && <Button disabled={mutation.busy || !verified} onClick={() => setOperation(pending.operation)}>Recover original continuation</Button>}</Stack>
    {mutation.message && <Alert severity="warning">ARTY could not verify the result. Refresh after a cancellation request or retry the original request; ARTY will not start a duplicate collection automatically.</Alert>}
    {receipt && <Alert severity="info">New collection status: {friendlyRunState(receipt.job.state)}.<Button color="inherit" component={Link} to={`${artimationRoot}/runs/${receipt.job.id}`}>View new run</Button></Alert>}
  </Stack></CardContent></Card>
  <ArtimationRunOperationalStatePanel id={run.id} artifactId={run.originArtifactId ?? undefined} hideArtifactLink />
  {evidenceEligible && <Stack spacing={2}><Typography variant="h6">Evidence</Typography><AuthoringReadState {...evidence} />
    {!evidence.loading && !evidence.error && !materialization && <Typography color="text.secondary">No collected evidence is recorded for this run.</Typography>}
    {materialization && materialization.assessmentId === run.assessmentId && (!run.originArtifactId || materialization.originArtifactId === run.originArtifactId) && <><Typography>{materialization.completedOutputCount === materialization.outputCount ? 'Evidence processing complete' : 'Evidence processing'} · {materialization.completedOutputCount} of {materialization.outputCount} outputs completed</Typography>
      {materialization.outputs.map(output => <Typography key={output.outputId} sx={{ overflowWrap: 'anywhere' }}>{output.outputKey} · {output.kind} · {output.completedAtUtc ? 'Materialized' : 'Pending materialization'}{output.artifactVersionId && permissions.includes(P.artifactView) && <Button component={Link} to={`/artifacts/${encodeURIComponent(output.artifactId)}?tab=versions&versionId=${encodeURIComponent(output.artifactVersionId)}`} aria-label={`View evidence version ${output.artifactVersionId}`}>View Artifact version</Button>}</Typography>)}</>}
    {evidence.error && <Typography color="text.secondary">ARTY could not verify collected evidence for this run.</Typography>}</Stack>}
  <Dialog open={operation !== null} onClose={() => !mutation.busy && setOperation(null)} fullWidth maxWidth="sm"><DialogTitle>{operation === 'cancel' ? 'Request cancellation?' : pending ? 'Recover original continuation?' : operation === 'retry' ? 'Retry this run?' : 'Re-run this collection?'}</DialogTitle>
    <DialogContent><Typography>{operation === 'cancel' ? 'ARTY will ask the active collection to stop. If it finishes at the same time, the final recorded result remains authoritative.' : 'ARTY checks the saved organization, automation and access settings before starting a new collection.'}</Typography></DialogContent>
    <DialogActions><Button disabled={mutation.busy} onClick={() => setOperation(null)}>Back</Button><Button disabled={mutation.busy || !verified} onClick={submit}>Confirm</Button></DialogActions></Dialog>
  </Stack>
}
