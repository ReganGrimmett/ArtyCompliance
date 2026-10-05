import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { cancelRun, continueRun, readRun, readRunEvidence, readRuns, type ArtimationRun, type RunAdmission, type RunContinuationBody } from '../../services/api/artimationRuns'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationCollectAction from './ArtimationCollectAction'
const terminal = (state: string) => ['Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(state)
const activeRun = (run: ArtimationRun) => !terminal(run.state)
const date = (value: string | null) => value ? new Date(value).toLocaleString() : 'Not recorded'
export default function ArtimationRunsPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <Runs key={stamp} />
}
function Runs() {
  const [skip, setSkip] = useState(0); const [state, setState] = useState(''); const [runner, setRunner] = useState(''); const [filter, setFilter] = useState({ state: '', runner: '' })
  const loader = useCallback((target: string, signal: AbortSignal) => readRuns(target, signal, skip, filter.state, filter.runner), [skip, filter])
  const read = useArtimationRead(loader, true)
  return <Stack spacing={2}><Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', justifyContent: 'space-between', gap: 2 }}><Typography variant="h6">Runs</Typography><ArtimationCollectAction label="+ Run Collection" /></Stack>
    <Stack component="form" direction={{ xs: 'column', md: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter({ state: state.trim(), runner: runner.trim() }) }}>
      <TextField label="Run state filter" value={state} onChange={event => setState(event.target.value)} slotProps={{ htmlInput: { maxLength: 64 } }} helperText="Match the persisted state, for example Running or Failed." />
      <TextField label="Runner type filter" value={runner} onChange={event => setRunner(event.target.value)} slotProps={{ htmlInput: { maxLength: 64 } }} />
      <Button type="submit">Apply filters</Button><Button onClick={read.reload}>Refresh runs</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No runs match this workspace and filter.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent><Typography variant="h6" component={Link} to={`${artimationRoot}/runs/${item.id}`} sx={{ overflowWrap: 'anywhere' }}>{item.runnerType} run · {item.state}</Typography>
      <Typography>{item.cloudEnvironment} · Attempts {item.attemptCount} of {item.maxAttempts}</Typography><Typography color="text.secondary">Queued: {date(item.queuedAtUtc)}</Typography>
      {item.cancellationRequested && <Typography>Cancellation requested</Typography>}</CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} runs</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}
export function ArtimationRunDetailPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session); const { runId = '' } = useParams()
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <RunDetail key={`${stamp}:${runId}`} id={runId} />
}
function RunDetail({ id }: { id: string }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readRun(target, id, signal), [id])
  const read = useArtimationRead(loader, true, id, { intervalMs: 5000, while: activeRun })
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/runs`}>Back to Runs</Button><AuthoringReadState {...read} />
    {read.data && <><Typography role="status" variant="body2" color="text.secondary">
      {read.error ? 'Live updates unavailable. Showing the last verified run state.' : activeRun(read.data) ? 'Live execution state refreshes automatically every 5 seconds.' : 'Execution settled; automatic refresh stopped.'}
      {read.updatedAt && ` Last verified: ${new Date(read.updatedAt).toLocaleTimeString()}`}
    </Typography><RunBody key={read.data.id} run={read.data} verified={!read.error} reload={read.reload} /></>}</Stack>
}
function RunBody({ run, verified, reload }: { run: ArtimationRun; verified: boolean; reload: () => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId; const permissions = session.context!.permissions
  const [operation, setOperation] = useState<'retry' | 'rerun' | 'cancel' | null>(null)
  const [pending, setPending] = useState<{ operation: 'retry' | 'rerun'; body: RunContinuationBody } | null>(null); const [receipt, setReceipt] = useState<RunAdmission | null>(null)
  const mutation = useAuthoringMutation()
  const evidenceLoader = useCallback((owner: string, signal: AbortSignal) => readRunEvidence(owner, run.id, signal), [run.id])
  const evidence = useArtimationRead(evidenceLoader, Boolean(run.assessmentId) && permissions.includes(P.artimationEvidenceView))
  const continuation = canCollectArtimation(permissions)
  const submit = () => void mutation.run(async signal => {
    if (!operation || !verified) return
    if (operation === 'cancel') { const result = await cancelRun(target, run.id, run.concurrencyToken, signal); if (!signal.aborted && (result.cancellationRequested || terminal(result.state))) { setOperation(null); reload() } return }
    const original = pending ?? { operation, body: { expectedConcurrencyToken: run.concurrencyToken, idempotencyKey: crypto.randomUUID() } }; setPending(original)
    const result = await continueRun(target, run, original.operation, original.body, signal)
    if (!signal.aborted) { setReceipt(result); setPending(null); setOperation(null) }
  })
  return <Stack spacing={3}><Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h5">{run.runnerType} run · {run.state}</Typography>
    <Typography>{run.cloudEnvironment} · Attempts {run.attemptCount} of {run.maxAttempts} · Timeout {run.timeoutSeconds}s</Typography>
    {([['Run', run.id], ['Execution', run.executionId], ['Correlation', run.correlationId], ['Target Organization', run.targetOrganizationId], ['Assessment', run.assessmentId ?? 'Organization collection'], ['Execution binding', run.executionBindingId]] as const).map(([label, value]) => <Typography key={label} sx={{ overflowWrap: 'anywhere' }}>{label}: {value}</Typography>)}
    <Typography>Queued: {date(run.queuedAtUtc)}</Typography><Typography>Started: {date(run.startedAtUtc)}</Typography><Typography>Completed: {date(run.completedAtUtc)}</Typography>
    {run.nextAttemptAtUtc && <Typography>Next attempt: {date(run.nextAttemptAtUtc)}</Typography>}
    {run.cancellationRequested && <Alert severity="info">Cancellation requested. The persisted state remains {run.state} until the server records settlement.</Alert>}
    {run.state === 'ReviewPending' && <Alert severity="warning">This execution requires governed human review before evidence can be treated as accepted.</Alert>}
    <Stack direction="row" useFlexGap sx={{ gap: 1, flexWrap: 'wrap' }}><Button disabled={mutation.busy || Boolean(pending)} onClick={reload}>Refresh run</Button>
      {!receipt && !pending && continuation && ['Failed', 'TimedOut'].includes(run.state) && permissions.includes(P.artimationRunsRetry) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('retry')}>Retry</Button>}
      {!receipt && !pending && continuation && terminal(run.state) && permissions.includes(P.artimationRunsRerun) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('rerun')}>Re-run</Button>}
      {!pending && !terminal(run.state) && !run.cancellationRequested && permissions.includes(P.artimationRunsCancel) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('cancel')}>Cancel run</Button>}
      {pending && <Button disabled={mutation.busy || !verified} onClick={() => setOperation(pending.operation)}>Recover original continuation</Button>}</Stack>
    {mutation.message && <Alert severity="warning">The operation outcome could not be verified. Refresh a cancellation request or recover the original continuation; a new execution will not be submitted automatically.</Alert>}
    {receipt && <Alert severity="info">Continuation persisted with state {receipt.job.state}.<Button color="inherit" component={Link} to={`${artimationRoot}/runs/${receipt.job.id}`}>View new run</Button></Alert>}
  </Stack></CardContent></Card>
  {permissions.includes(P.artimationEvidenceView) && run.assessmentId && <Stack spacing={2}><Typography variant="h6">Evidence materialization</Typography><AuthoringReadState {...evidence} />
    {evidence.data && evidence.data.assessmentId === run.assessmentId && <><Typography>{evidence.data.state} · {evidence.data.completedOutputCount} of {evidence.data.outputCount} outputs completed</Typography>
      {evidence.data.outputs.map(output => <Typography key={output.outputId} sx={{ overflowWrap: 'anywhere' }}>{output.outputKey} · {output.kind} · {output.completedAtUtc ? 'Materialized' : 'Pending materialization'}</Typography>)}</>}
    {evidence.error && <Typography color="text.secondary">No evidence materialization could be verified for this run. Technical success alone does not establish accepted evidence.</Typography>}</Stack>}
  <Dialog open={operation !== null} onClose={() => !mutation.busy && setOperation(null)} fullWidth maxWidth="sm"><DialogTitle>{operation === 'cancel' ? 'Request cancellation?' : pending ? 'Recover original continuation?' : operation === 'retry' ? 'Retry this run?' : 'Re-run this collection?'}</DialogTitle>
    <DialogContent><Typography>{operation === 'cancel' ? 'Cancellation is requested against the current server version. Late completion remains governed by server settlement.' : 'Admission revalidates the original Target, source and Connection authority. A new execution is queued with its own immutable identity.'}</Typography></DialogContent>
    <DialogActions><Button disabled={mutation.busy} onClick={() => setOperation(null)}>Back</Button><Button disabled={mutation.busy || !verified} onClick={submit}>Confirm</Button></DialogActions></Dialog>
  </Stack>
}
