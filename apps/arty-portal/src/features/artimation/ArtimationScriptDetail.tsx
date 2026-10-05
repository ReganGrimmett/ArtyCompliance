import ArtimationTestConnectionPicker, { type ConnectionSelection } from './ArtimationTestConnectionPicker'
import { parseScriptContract, serializeScriptContract } from './artimationScriptContract'
import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { authoringWrite, readScriptDetail, readScriptVersions, readScriptSource, readScriptTestRuns,
  type ScriptDetail, type ScriptDraft, type ScriptValidation } from '../../services/api/artimationAuthoring'
import { artimationRoot, artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtimationScriptDetailPage() {
  const session = useArtySession(); const { scriptId } = useParams()
  if (!scriptId || !canAuthorArtimation(session.context, P.artimationScriptView)) return <Alert severity="info">Script details require the direct source owner workspace.</Alert>
  return <Detail key={`${artimationSessionStamp(session)}:${scriptId}`} id={scriptId} />
}
function Detail({ id }: { id: string }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readScriptDetail(target, id, signal), [id])
  const read = useArtimationRead(loader, true, id)
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/scripts`} sx={{ alignSelf: 'flex-start' }}>Back to Script Library</Button>
    <AuthoringReadState {...read} />{read.data && <Editor key={read.data.state.concurrencyToken} detail={read.data} reload={read.reload} />}</Stack>
}
function Editor({ detail, reload }: { detail: ScriptDetail; reload: () => void }) {
  const session = useArtySession(); const state = detail.state
  const [draft, setDraft] = useState<ScriptDraft>(detail.draft?.draft ?? { name: state.key, description: null,
    runtimeEngine: 'PowerShell7', content: '', parameters: [], outputs: [], requiredModules: [], requiredRunnerCapabilities: [] })
  const [contract, setContract] = useState(serializeScriptContract(draft))
  const [validation, setValidation] = useState<ScriptValidation | null>(null)
  const [connection, setConnection] = useState<ConnectionSelection>({ connectionId: '', connectionVersionId: '' }); const [parameters, setParameters] = useState('{}')
  const [source, setSource] = useState<{ version: number; content: string } | null>(null)
  const mutation = useAuthoringMutation()
  const versionsLoader = useCallback((target: string, signal: AbortSignal) => readScriptVersions(target, state.id, signal), [state.id])
  const versions = useArtimationRead(versionsLoader, true, state.id)
  const runsLoader = useCallback((target: string, signal: AbortSignal) => readScriptTestRuns(target, state.id, signal), [state.id])
  const runs = useArtimationRead(runsLoader, true, state.id)
  const writable = state.status !== 'Retired'
  const editable = writable && canAuthorArtimation(session.context, P.artimationScriptEdit)
  const saved = JSON.stringify(draft) === JSON.stringify(detail.draft?.draft) && contract === serializeScriptContract(draft)
  const tested = validation?.succeeded ? runs.data?.find(run => run.state === 'Succeeded' && run.targetOrganizationId === session.context?.targetOrganizationId && run.validationSnapshotId === validation.id && run.testSnapshotId) : null
  const change = <K extends keyof ScriptDraft>(field: K, value: ScriptDraft[K]) => { setDraft(current => ({ ...current, [field]: value })); setValidation(null) }
  const write = (action: string, body: unknown, method: 'post' | 'put' = 'post') => void mutation.run(async signal => {
    await authoringWrite(session.context!.targetOrganizationId, 'scripts', state.id, action, body, signal, method)
    if (!signal.aborted) reload()
  })
  return <Stack spacing={3}>
    <Stack><Typography variant="h6">{state.key}</Typography><Typography color="text.secondary">{state.status} · {state.sourceType}</Typography></Stack>
    <Alert severity="info">Script source remains protected by the source owner lifecycle. Publication requires server validation and a successful governed runner test.</Alert>
    <TextField label="Script name" value={draft.name} disabled={!editable || mutation.busy} onChange={event => change('name', event.target.value)} />
    <TextField label="Description" multiline value={draft.description ?? ''} disabled={!editable || mutation.busy} onChange={event => change('description', event.target.value || null)} />
    <TextField select label="Runtime engine" value={draft.runtimeEngine} disabled={!editable || mutation.busy} onChange={event => change('runtimeEngine', event.target.value)}><MenuItem value="PowerShell7">PowerShell 7</MenuItem><MenuItem value="WindowsPowerShell51">Windows PowerShell 5.1</MenuItem></TextField>
    <TextField label="PowerShell source" multiline minRows={12} value={draft.content} disabled={!editable || mutation.busy} onChange={event => change('content', event.target.value)} slotProps={{ input: { sx: { fontFamily: 'monospace', fontSize: '0.95rem' } } }} />
    <TextField label="Parameter, output and module contract" multiline minRows={7} value={contract} disabled={!editable || mutation.busy} onChange={event => { setContract(event.target.value); setValidation(null) }} helperText="Advanced JSON contract: parameters, outputs, requiredModules and requiredRunnerCapabilities." />
    {mutation.message && <Alert severity="error" action={<Button onClick={reload}>Reload server version</Button>}>{mutation.message}</Alert>}
    {validation && <Alert severity={validation.succeeded ? 'success' : 'warning'}>{validation.succeeded ? 'Saved Script passed server validation.' : 'Script validation did not pass. Review the source and contract.'}</Alert>}
    <Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap' }}>
      {editable && <Button variant="contained" disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
        const parsed = parseScriptContract(contract)
        await authoringWrite(session.context!.targetOrganizationId, 'scripts', state.id, 'draft', { expectedConcurrencyToken: state.concurrencyToken, draft: { ...draft, ...parsed } }, signal, 'put')
        if (!signal.aborted) reload()
      })}>Save Script draft</Button>}
      {writable && canAuthorArtimation(session.context, P.artimationScriptValidate) && <Button disabled={mutation.busy || !saved} onClick={() => void mutation.run(async signal => {
        const value = await authoringWrite<ScriptValidation>(session.context!.targetOrganizationId, 'scripts', state.id, 'validate', { expectedConcurrencyToken: state.concurrencyToken }, signal)
        if (!signal.aborted) setValidation(value)
      })}>Validate Script</Button>}
      {writable && canAuthorArtimation(session.context, P.artimationScriptPublish) && <Button disabled={mutation.busy || !tested || !saved} onClick={() => write('publish', { expectedConcurrencyToken: state.concurrencyToken, validationSnapshotId: validation!.id, testSnapshotId: tested!.testSnapshotId })}>Publish tested Script</Button>}
      {writable && canAuthorArtimation(session.context, P.artimationScriptRetire) && <Button color="warning" disabled={mutation.busy} onClick={() => write('retire', { expectedConcurrencyToken: state.concurrencyToken })}>Retire Script</Button>}
    </Stack>
    {writable && canAuthorArtimation(session.context, P.artimationScriptTest) && <Card variant="outlined"><CardContent><Stack spacing={2}>
      <Typography variant="h6">Governed Script test</Typography>
      {canAuthorArtimation(session.context, P.artimationConnectionView) ? <ArtimationTestConnectionPicker value={connection} onChange={setConnection} disabled={mutation.busy} /> : <Alert severity="info">Connection view permission is required to select an approved test Connection.</Alert>}
      <TextField label="Test parameter values" multiline minRows={3} value={parameters} onChange={event => setParameters(event.target.value)} />
      <Button disabled={mutation.busy || !validation?.succeeded || !saved || !canAuthorArtimation(session.context, P.artimationConnectionView) || !connection.connectionId || !connection.connectionVersionId} onClick={() => void mutation.run(async signal => {
        await authoringWrite(session.context!.targetOrganizationId, 'scripts', state.id, 'test-runs', { expectedConcurrencyToken: state.concurrencyToken, validationSnapshotId: validation!.id,
          connectionId: connection.connectionId, connectionVersionId: connection.connectionVersionId, parameters: JSON.parse(parameters), timeoutSeconds: null }, signal)
        if (!signal.aborted) runs.reload()
      })}>Queue governed test</Button>
    </Stack></CardContent></Card>}
    <Stack direction="row" sx={{ justifyContent: 'space-between' }}><Typography variant="h6">Test runs</Typography><Button onClick={runs.reload}>Refresh test runs</Button></Stack><AuthoringReadState {...runs} />
    {runs.data?.length === 0 && <Alert severity="info">No governed test runs have been requested.</Alert>}
    {runs.data?.map(run => <Card key={run.id} variant="outlined"><CardContent><Typography>{run.state}</Typography><Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>{run.id}</Typography>
      {canAuthorArtimation(session.context, P.artimationScriptTest) && !['Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(run.state) && <Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
        await authoringWrite(session.context!.targetOrganizationId, 'scripts', state.id, `test-runs/${run.id}/cancel`, { expectedConcurrencyToken: run.concurrencyToken }, signal)
        if (!signal.aborted) runs.reload()
      })}>Cancel test</Button>}</CardContent></Card>)}
    <Typography variant="h6">Immutable Script versions</Typography><AuthoringReadState {...versions} />
    {versions.data?.length === 0 && <Alert severity="info">This Script has no published versions.</Alert>}
    {versions.data?.map(version => <Card variant="outlined" key={version.scriptVersionId}><CardContent><Typography>Version {version.versionNumber} · {version.runtimeEngine}</Typography>
      <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Fingerprint: {version.publicationFingerprint}</Typography>
      <Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => { const value = await readScriptSource(session.context!.targetOrganizationId, state.id, version.scriptVersionId, signal); if (!signal.aborted) setSource({ version: version.versionNumber, content: value.content }) })}>View protected version source</Button>
    </CardContent></Card>)}
    {source && <TextField multiline minRows={8} label={`Version ${source.version} source`} value={source.content} slotProps={{ input: { readOnly: true } }} />}
  </Stack>
}
