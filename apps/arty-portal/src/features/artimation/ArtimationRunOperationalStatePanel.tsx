import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readRunOperationalState, type RunOperationalState } from '../../services/api/artimationRuns'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { buildArtifactWorkspaceRoute } from '../artifacts/models/artifactWorkspaceRouteModel'
import { friendlyRunState } from './artimationDisplayLabels'
const active = (data: RunOperationalState) => !['Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(data.state)
const date = (value: string | null) => value ? new Date(value).toLocaleString() : 'Not recorded'
function Paging({ skip, take, totalCount, count, set, label }: { skip: number; take: number; totalCount: number; count: number; set: (value: number) => void; label: string }) {
  return <Stack direction="row" useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap', gap: 1 }}><Button aria-label={`Previous ${label}`} disabled={!skip} onClick={() => set(Math.max(0, skip - take))}>Previous</Button><Typography variant="body2">Showing {count} of {totalCount} {label}</Typography><Button aria-label={`Next ${label}`} disabled={skip + count >= totalCount} onClick={() => set(skip + take)}>Next</Button></Stack>
}
export default function ArtimationRunOperationalStatePanel({ id, artifactId, hideArtifactLink = false }: { id: string; artifactId?: string; hideArtifactLink?: boolean }) {
  const session = useArtySession(); const [nodeSkip, setNodeSkip] = useState(0); const [attemptSkip, setAttemptSkip] = useState(0); const [transitionSkip, setTransitionSkip] = useState(0)
  const canArtifact = Boolean(session.context?.permissions.includes(P.artifactView)); const canRecipes = canArtifact && Boolean(session.context?.permissions.includes(P.artimationAutomationView)); const canAudit = Boolean(session.context?.permissions.includes(P.artimationAuditView))
  const loader = useCallback(async (target: string, signal: AbortSignal) => { const data = await readRunOperationalState(target, id, signal, nodeSkip, attemptSkip, transitionSkip); if (artifactId && data.summary.originArtifactId !== artifactId) throw new Error('Unexpected Artifact execution observations.'); return data }, [id, artifactId, nodeSkip, attemptSkip, transitionSkip])
  const read = useArtimationRead(loader, Boolean(session.context?.permissions.includes(P.artimationRunsView)), JSON.stringify([id, artifactId, nodeSkip, attemptSkip, transitionSkip]), { intervalMs: 5000, while: active })
  const data = read.data; const source = data?.summary
  return <Stack spacing={2}><Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 1 }}><Typography variant="h6">Workflow progress</Typography><Button onClick={read.reload}>Refresh progress</Button></Stack><AuthoringReadState {...read} />
    {read.error && data && <Alert severity="warning">Live progress is unavailable. Showing the last verified workflow status.</Alert>}
    <Alert severity="info">Progress comes from ARTY’s saved execution records. Secure browser activity is not streamed into the portal.</Alert>
    {data && source && <><Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="body2">Status: {friendlyRunState(data.state)} · Verified {date(data.asOfUtc)}</Typography>
      <Typography>Artifact: {canArtifact && source.artifactName ? source.artifactName : 'Configured Artifact'}</Typography>
      <Typography>Automation: {canRecipes && source.recipeName ? `${source.recipeName}${source.recipeVersionNumber ? ` · Version ${source.recipeVersionNumber}` : ''}` : 'Saved workflow'}</Typography>
      {!hideArtifactLink && canArtifact && source.originArtifactId && <Button component={Link} to={buildArtifactWorkspaceRoute(source.originArtifactId, 'automation')} sx={{ color: 'primary.dark', alignSelf: 'flex-start' }}>Open originating Artifact Automation</Button>}
      <Typography>{source.settledNodeCount} of {source.nodeCount} workflow steps completed{source.runningNodeCount ? ` · ${source.runningNodeCount} in progress` : ''}</Typography>
      {source.evidenceState && <Typography>Evidence: {source.completedOutputCount} of {source.outputCount} outputs processed · {source.evidenceState}</Typography>}
      <Typography variant="body2" color="text.secondary">ARTY saves workflow progress and collection attempts so this page can recover after a refresh.</Typography>
    </Stack></CardContent></Card>
    <Typography variant="h6">Current and completed steps</Typography>
    {data.nodes.totalCount === 0 && <Typography color="text.secondary">No workflow progress is recorded yet.</Typography>}
    {data.nodes.items.length > 0 && <TableContainer component={Card} variant="outlined" tabIndex={0} role="region" aria-label="Scrollable workflow step observations" sx={{ maxWidth: '100%', overflowX: 'auto' }}><Table aria-label="Persisted workflow steps" sx={{ minWidth: canAudit ? 900 : 600 }}><TableHead><TableRow>{(canAudit ? ['Step', 'Type', 'Status', 'Executions', 'Retries', 'Iterations', 'Updated', 'Failure code'] : ['Step', 'Status', 'Attempts', 'Updated']).map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead><TableBody>{data.nodes.items.map((node, index) => <TableRow key={node.id}>{canAudit ? <><TableCell sx={{ overflowWrap: 'anywhere', maxWidth: 280 }}>{node.nodeId}</TableCell><TableCell>{node.nodeType}</TableCell><TableCell>{friendlyRunState(node.state)}</TableCell><TableCell>{node.executionCount}</TableCell><TableCell>{node.retryCount}</TableCell><TableCell>{node.iterationCount}</TableCell><TableCell>{date(node.updatedAtUtc)}</TableCell><TableCell sx={{ overflowWrap: 'anywhere' }}>{node.failureCode ?? 'None'}</TableCell></> : <><TableCell>Step {nodeSkip + index + 1}</TableCell><TableCell>{friendlyRunState(node.state)}</TableCell><TableCell>{node.executionCount}</TableCell><TableCell>{date(node.updatedAtUtc)}</TableCell></>}</TableRow>)}</TableBody></Table></TableContainer>}
    <Paging {...data.nodes} count={data.nodes.items.length} set={setNodeSkip} label="workflow steps" />
    <Typography variant="h6">{canAudit ? 'Attempt and lease history' : 'Collection attempts'}</Typography>
    {data.attempts.totalCount === 0 && <Typography color="text.secondary">No collection attempt is recorded yet.</Typography>}
    {data.attempts.items.map(attempt => <Card key={attempt.id} variant="outlined"><CardContent><Stack spacing={.5}><Typography sx={{ fontWeight: 700 }}>Attempt {attempt.attemptNumber} · {friendlyRunState(attempt.state)}</Typography>{canAudit && <><Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Runner: {attempt.runnerInstanceId} · Build {attempt.applicationVersion || 'Not recorded'}</Typography><Typography variant="body2">Lease acquired: {date(attempt.leaseAcquiredAtUtc)} · Recorded expiry: {date(attempt.leaseExpiresAtUtc)}</Typography><Typography variant="body2">Heartbeat: {date(attempt.lastHeartbeatAtUtc)}</Typography></>}<Typography variant="body2">Started: {date(attempt.startedAtUtc)} · Finished: {date(attempt.completedAtUtc)}</Typography>{canAudit && <Typography variant="body2">Retryable result: {attempt.retryable ? 'Yes' : 'No'} · Failure code: {attempt.failureCode ?? 'None'}</Typography>}</Stack></CardContent></Card>)}
    <Paging {...data.attempts} count={data.attempts.items.length} set={setAttemptSkip} label="attempts" />
    {canAudit && data.provenance && <Card variant="outlined"><CardContent><Typography variant="h6">Immutable Actor / Target provenance</Typography><Stack spacing={.5} sx={{ mt: 1, overflowWrap: 'anywhere' }}><Typography variant="body2">Actor Organization: {data.provenance.actorOrganizationId}</Typography><Typography variant="body2">Target Organization: {data.provenance.targetOrganizationId}</Typography><Typography variant="body2">Requested by: {data.provenance.requestedByUserId ?? 'Not recorded'} · Access path: {data.provenance.accessPath}</Typography><Typography variant="body2">Grant: {data.provenance.accessGrantId ?? 'Direct access'}</Typography></Stack></CardContent></Card>}
    {canAudit && data.transitions && <><Typography variant="h6">Execution audit transitions</Typography>{data.transitions.items.map(event => <Typography key={event.id} variant="body2" sx={{ overflowWrap: 'anywhere' }}>#{event.sequenceNumber} · {event.fromState ?? 'Created'} → {event.toState} · {event.reasonCode} · {date(event.occurredAtUtc)}</Typography>)}{data.transitions.totalCount === 0 && <Typography>No execution transitions recorded.</Typography>}<Paging {...data.transitions} count={data.transitions.items.length} set={setTransitionSkip} label="audit transitions" /></>}
    </>}
  </Stack>
}
