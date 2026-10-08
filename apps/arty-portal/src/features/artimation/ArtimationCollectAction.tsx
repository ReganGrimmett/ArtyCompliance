import ArtifactArtimationCollectAction from './ArtifactArtimationCollectAction'
import { ArtimationAssessmentPicker } from './ArtimationExecutionPickers'
import { lazy, Suspense, useCallback, useState } from 'react'
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { admitRun, readExecutionAutomation, type ManualRunBody, type RunAdmission } from '../../services/api/artimationRuns'
import { readArtimationAutomations } from '../../services/api/artimationWorkspace'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationTestConnectionPicker, { type ConnectionSelection } from './ArtimationTestConnectionPicker'
const ArtimationArtifactRunDetail = lazy(() => import('./ArtimationRunDetail').then(module => ({ default: module.ArtimationArtifactRunDetail })))
export default function ArtimationCollectAction({ definitionId = '', versionId = '', assessmentId = null, artifactId, expectedTargetOrganizationId, label = 'Run Now', disabled = false, onAdmitted }: { definitionId?: string; versionId?: string; assessmentId?: string | null; artifactId?: string; expectedTargetOrganizationId?: string; label?: string; disabled?: boolean; onAdmitted?: () => void }) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (expectedTargetOrganizationId && expectedTargetOrganizationId !== session.context?.targetOrganizationId) return null
  if (!stamp || !canCollectArtimation(session.context?.permissions) || assessmentId && !session.context?.permissions.includes(P.assessmentView)) return null
  if (!assessmentId && (artifactId || !definitionId && !versionId)) return <ArtifactArtimationCollectAction artifactId={artifactId} expectedTargetOrganizationId={expectedTargetOrganizationId ?? session.context!.targetOrganizationId} label={label} disabled={disabled} onAdmitted={onAdmitted} />
  return <Collect key={`${stamp}:${artifactId}:${definitionId}:${versionId}:${assessmentId}`} definitionId={definitionId} versionId={versionId} assessmentId={assessmentId} artifactId={artifactId} label={label} disabled={disabled} onAdmitted={onAdmitted} />
}
function Collect({ definitionId, versionId, assessmentId, artifactId, label, disabled, onAdmitted }: { definitionId: string; versionId: string; assessmentId: string | null; artifactId?: string; label: string; disabled: boolean; onAdmitted?: () => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId
  const [open, setOpen] = useState(false); const [showRun, setShowRun] = useState(false); const [visibleRun, setVisibleRun] = useState<string | null>(null); const [skip, setSkip] = useState(0); const [selected, setSelected] = useState({ id: definitionId, version: versionId })
  const [selectedAssessment, setSelectedAssessment] = useState<string | null>(assessmentId)
  const [connection, setConnection] = useState<ConnectionSelection>({ connectionId: '', connectionVersionId: '' }); const [variables, setVariables] = useState('{}')
  const [pending, setPending] = useState<ManualRunBody | null>(null); const [receipt, setReceipt] = useState<RunAdmission | null>(null); const mutation = useAuthoringMutation()
  const listLoader = useCallback((owner: string, signal: AbortSignal) => readArtimationAutomations(owner, signal, skip), [skip])
  const inventory = useArtimationRead(listLoader, open && !definitionId)
  const loader = useCallback((owner: string, signal: AbortSignal) => readExecutionAutomation(owner, selected.id, selected.version, signal), [selected.id, selected.version])
  const automation = useArtimationRead(loader, open && Boolean(selected.id && selected.version))
  const validVariables = (() => { try { const value: unknown = JSON.parse(variables); return value !== null && typeof value === 'object' && !Array.isArray(value) } catch { return false } })()
  const submit = () => void mutation.run(async signal => {
    if (!automation.data || !connection.connectionVersionId) return
    const body = pending ?? { artifactDefinitionId: automation.data.artifactDefinitionId, artifactDefinitionVersionId: automation.data.artifactDefinitionVersionId,
      ...connection, assessmentId: selectedAssessment, idempotencyKey: crypto.randomUUID(), initialVariablesJson: variables }
    setPending(body)
    const result = await admitRun(target, body, signal)
    if (!signal.aborted) { setReceipt(result); setVisibleRun(result.job.id); setPending(null); onAdmitted?.() }
  })
  return <><Button variant="outlined" disabled={disabled} onClick={() => setOpen(true)}>{label}</Button>
    <Dialog open={open} onClose={() => !mutation.busy && setOpen(false)} fullWidth maxWidth="md"><DialogTitle>Run collection</DialogTitle><DialogContent><Stack spacing={2} sx={{ pt: 1 }}>
      <Typography>Target: {session.context!.targetOrganizationName}</Typography>
      {assessmentId && <Typography sx={{ overflowWrap: 'anywhere' }}>Assessment: {assessmentId}</Typography>}
      {!definitionId && <><AuthoringReadState {...inventory} /><TextField select label="Artifact automation version" value={inventory.data?.items.some(item => item.artifactDefinitionVersionId === selected.version) ? selected.version : ''} disabled={mutation.busy || Boolean(pending) || Boolean(receipt)} onChange={event => {
        const item = inventory.data?.items.find(value => value.artifactDefinitionVersionId === event.target.value); setSelected({ id: item?.artifactDefinitionId ?? '', version: item?.artifactDefinitionVersionId ?? '' }); setConnection({ connectionId: '', connectionVersionId: '' })
      }}><MenuItem value="" disabled>Select a published automation</MenuItem>{inventory.data?.items.map(item => <MenuItem key={item.artifactDefinitionVersionId} value={item.artifactDefinitionVersionId}>{item.name} · Version {item.versionNumber}</MenuItem>)}</TextField>
        {inventory.data && <Stack direction="row" spacing={1}><Button disabled={!skip || Boolean(pending) || Boolean(receipt)} onClick={() => { setSkip(Math.max(0, skip - 25)); setSelected({ id: '', version: '' }) }}>Previous automations</Button><Button disabled={skip + inventory.data.items.length >= inventory.data.totalCount || Boolean(pending) || Boolean(receipt)} onClick={() => { setSkip(skip + 25); setSelected({ id: '', version: '' }) }}>Next automations</Button></Stack>}</>}
      {!assessmentId && session.context!.permissions.includes(P.assessmentView) && <ArtimationAssessmentPicker value={selectedAssessment} onChange={setSelectedAssessment} disabled={mutation.busy || Boolean(pending) || Boolean(receipt)} />}
      <AuthoringReadState {...automation} />
      {automation.data && <><Typography variant="h6">{automation.data.name} · Version {automation.data.versionNumber}</Typography>
        <Typography color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>Recipe version: {automation.data.recipeVersionId}</Typography>
        <ArtimationTestConnectionPicker labelPrefix="Collection" value={connection} onChange={setConnection} disabled={mutation.busy || Boolean(pending) || Boolean(receipt)} />
        <TextField label="Runtime variables (JSON)" multiline minRows={3} value={variables} disabled={mutation.busy || Boolean(pending) || Boolean(receipt)} onChange={event => setVariables(event.target.value)} slotProps={{ htmlInput: { maxLength: 65536 }, formHelperText: { sx: { color: "text.secondary", "&.Mui-disabled": { color: "text.secondary" } } } }} helperText="Named nonsecret variables only. Credential references come from the governed Connection." /></>}
      {mutation.message && <Alert severity="warning">Admission outcome is unverified. Retry the original request to recover its receipt; it will use the same idempotency key.</Alert>}
      {pending && !mutation.busy && <Alert severity="info">The original request remains pinned. Changing configuration is disabled until its outcome is reconciled.</Alert>}
      {receipt && <Alert severity="info">Persisted run state: {receipt.job.state}. Admission does not establish successful collection.
        {session.context!.permissions.includes(P.artimationRunsView) && (artifactId ? <Button color="inherit" onClick={() => setShowRun(true)}>View Artifact run</Button> : <Button color="inherit" component={Link} to={`${artimationRoot}/runs/${receipt.job.id}`}>View run</Button>)}</Alert>}
      {artifactId && receipt && showRun && <Suspense fallback={<Typography>Loading run details…</Typography>}><ArtimationArtifactRunDetail runId={visibleRun ?? receipt.job.id} artifactId={artifactId} onContinuation={id => { setVisibleRun(id); onAdmitted?.() }} /></Suspense>}
    </Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setOpen(false)}>Close</Button>
      {!receipt && <Button variant="contained" disabled={mutation.busy || !automation.data || !connection.connectionVersionId || !validVariables} onClick={submit}>{pending ? 'Retry original admission' : 'Queue collection'}</Button>}</DialogActions></Dialog></>
}
