import { lazy, Suspense, useCallback, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readArtifactAutomationRuntime, type ArtifactAutomationRuntime } from '../../services/api/artifactAutomationExperience'
import { artimationRoot } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
const ArtimationArtifactRunDetail = lazy(() => import('./ArtimationRunDetail').then(module => ({ default: module.ArtimationArtifactRunDetail })))
const active = (data: ArtifactAutomationRuntime) => data.activeRunCount > 0 || (data.activeScheduleCount ?? 0) > 0
const date = (value: string | null) => value ? new Date(value).toLocaleString() : 'Not started'
function duration(start: string | null, end: string | null) {
  if (!start || !end) return end ? 'Not recorded' : 'Pending settlement'
  return `${Math.max(0, Math.round((Date.parse(end) - Date.parse(start)) / 1000))}s`
}
export type ArtifactRuntimeRead = { data: ArtifactAutomationRuntime | null; loading: boolean; error: boolean; updatedAt: number | null; reload: () => void }
export default function ArtifactAutomationRunHistory({ artifactId, dashboard }: { artifactId: string; dashboard?: (read: ArtifactRuntimeRead) => React.ReactNode }) {
  const session = useArtySession(); const [skip, setSkip] = useState(0); const [selected, setSelected] = useState<string | null>(null)
  const allowed = Boolean(session.context?.permissions.includes(P.artimationRunsView))
  const evidenceVisible = Boolean(session.context?.permissions.includes(P.artimationEvidenceView))
  const loader = useCallback((target: string, signal: AbortSignal) => readArtifactAutomationRuntime(target, artifactId, signal, skip), [artifactId, skip])
  const read = useArtimationRead(loader, allowed, `${artifactId}:${skip}`, { intervalMs: 5000, while: active })
  if (!allowed) return <>{dashboard?.(read)}<Alert severity="info">Run viewing permission is required to inspect this Artifact’s execution history.</Alert></>
  return <>{dashboard?.(read)}<Card id="artifact-automation-run-history" variant="outlined" sx={{ borderRadius: '12px', boxShadow: 'none', minWidth: 0 }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
    <Stack spacing={1.5}><Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: 1 }}>
      <Box><Typography variant="h6" sx={{ fontWeight: 800 }}>Recent Runs</Typography><Typography variant="body2" color="text.secondary">Executions bound to this Artifact’s immutable automation origin.</Typography></Box>
      <Button onClick={read.reload}>Refresh Artifact runs</Button>
    </Stack><AuthoringReadState {...read} />
    {read.data && <><Typography role="status" variant="body2" color="text.secondary">{read.error ? 'Live updates unavailable. Showing the last verified execution history.' : read.data.activeRunCount > 0 ? `${read.data.activeRunCount} active execution${read.data.activeRunCount === 1 ? '' : 's'} · updates every 5 seconds` : 'No active executions'}{read.updatedAt && ` · Verified ${new Date(read.updatedAt).toLocaleTimeString()}`}</Typography>
      {read.data.runs.totalCount === 0 ? <Alert severity="info">No executions have been recorded for this Artifact. Publishing a binding does not start collection.</Alert> : <TableContainer sx={{ overflowX: 'auto' }}><Table size="small" aria-label="Artifact automation recent runs" sx={{ minWidth: 700 }}><TableHead><TableRow>{['Execution ID', 'Started', 'Duration', 'Status', 'Outputs', 'Details'].map(name => <TableCell key={name}>{name}</TableCell>)}</TableRow></TableHead><TableBody>
        {read.data.runs.items.map(run => <TableRow key={run.id}><TableCell sx={{ maxWidth: 260, overflowWrap: 'anywhere' }}>{run.executionId}</TableCell><TableCell>{date(run.startedAtUtc)}</TableCell><TableCell>{duration(run.startedAtUtc, run.completedAtUtc)}</TableCell><TableCell><Chip size="small" variant="outlined" label={run.cancellationRequested ? `${run.state} · Cancel requested` : run.state} color={run.state === 'Succeeded' ? 'success' : ['Failed', 'TimedOut'].includes(run.state) ? 'error' : 'default'} /></TableCell><TableCell>{!evidenceVisible ? 'Evidence viewing permission required' : run.evidenceState ? `${run.completedOutputCount}/${run.outputCount} · ${run.evidenceState}` : 'No materialization recorded'}</TableCell><TableCell><Button onClick={() => setSelected(run.id)} aria-label={`View execution ${run.executionId}`}>View Run</Button></TableCell></TableRow>)}
      </TableBody></Table></TableContainer>}
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous Artifact runs</Button><Typography variant="body2">{read.data.runs.totalCount} executions</Typography><Button disabled={skip + read.data.runs.items.length >= read.data.runs.totalCount} onClick={() => setSkip(skip + 25)}>Next Artifact runs</Button></Stack>
    </>}
    <Dialog open={selected !== null} onClose={() => setSelected(null)} fullWidth maxWidth="lg"><DialogTitle>Artifact collection run</DialogTitle><DialogContent>{selected && <Suspense fallback={<Typography>Loading run details…</Typography>}><ArtimationArtifactRunDetail runId={selected} artifactId={artifactId} onContinuation={id => { setSelected(id); read.reload() }} /></Suspense>}</DialogContent><DialogActions>{selected && <Button component={Link} to={`${artimationRoot}/runs/${selected}`}>Open operational Run Detail</Button>}<Button onClick={() => setSelected(null)}>Close run details</Button></DialogActions></Dialog>
  </Stack></CardContent></Card></>
}