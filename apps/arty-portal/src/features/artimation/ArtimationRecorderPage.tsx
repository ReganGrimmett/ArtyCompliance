import { useCallback, useEffect, useRef, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { apiClient } from '../../services/api/client'
import { authoringPath, authoringWrite, readRecipeDetail } from '../../services/api/artimationAuthoring'
import { downloadReferenceImage, readRecording, readReferenceImages, recipeAssetPath, uploadReferenceImage, writeRecording, type RecorderCapabilities, type RecordingState, type ReferenceImage } from '../../services/api/artimationRecorder'
import { artimationRoot, artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationLiveRecorderControls from './ArtimationLiveRecorderControls'
import ArtimationTestConnectionPicker, { type ConnectionSelection } from './ArtimationTestConnectionPicker'
export default function ArtimationRecorderPage() {
  const session = useArtySession(); const { recipeId } = useParams()
  if (!recipeId || !canAuthorArtimation(session.context, P.artimationAutomationView)) return <Alert severity="info">Recording requires the direct Recipe owner workspace.</Alert>
  return <Recorder key={`${artimationSessionStamp(session)}:${recipeId}`} recipe={recipeId} />
}
function Recorder({ recipe, onBack }: { recipe: string; onBack?: () => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId; const [search, setSearch] = useSearchParams()
  const sessionId = search.get('recording'); const requestId = useRef(crypto.randomUUID())
  const [recording, setRecording] = useState<RecordingState | null>(null); const [connection, setConnection] = useState<ConnectionSelection>({ connectionId: '', connectionVersionId: '' })
  const [actionType, setActionType] = useState(''); const [values, setValues] = useState<Record<string, string>>({}); const [notice, setNotice] = useState<string | null>(null)
  const mutation = useAuthoringMutation()
  const loader = useCallback(async (owner: string, signal: AbortSignal) => {
    const [detail, capabilities] = await Promise.all([readRecipeDetail(owner, recipe, signal), apiClient.get<RecorderCapabilities>(authoringPath(owner, 'recipes') + '/capabilities', { signal })])
    return { detail, capabilities: capabilities.data }
  }, [recipe])
  const read = useArtimationRead(loader, true, recipe)
  const recordingLoader = useCallback((owner: string, signal: AbortSignal) => readRecording(owner, recipe, sessionId!, signal), [recipe, sessionId])
  const resumed = useArtimationRead(recordingLoader, Boolean(sessionId), sessionId ?? '')
  const active = recording?.sessionId === sessionId ? recording : resumed.data
  const editable = read.data?.detail.recipe.state.status !== 'Retired' && canAuthorArtimation(session.context, P.artimationAutomationEdit)
  const canRecord = editable && canAuthorArtimation(session.context, P.artimationValidationTest)
  const actions = read.data?.capabilities.recordingActions.filter(value => !value.requiredPermission || session.context!.permissions.includes(value.requiredPermission)) ?? []
  const selected = actions.find(value => value.actionType === actionType)
  const isRecording = active?.state === 'Recording'
  const operate = (name: string, body: unknown) => void mutation.run(async signal => {
    const next = await writeRecording(target, recipe, active!.sessionId, name, body, signal)
    if (!signal.aborted) setRecording(next)
  })
  return <Stack spacing={2}>{onBack ? <Button onClick={onBack} sx={{ alignSelf: 'flex-start' }}>Back to Artifact Designer</Button> : <Button component={Link} to={`${artimationRoot}/recipes/${recipe}`} sx={{ alignSelf: 'flex-start' }}>Back to Recipe</Button>}
    <Typography variant="h6">Recording and reference images</Typography><AuthoringReadState {...read} /><AuthoringReadState {...resumed} />
    <Alert severity="info">Sessions bind one source owner, saved Recipe draft and approved Connection version. Recorded fill values use named variables; credentials and literal form values are never recorded.</Alert>
    {read.data && !active && <Stack spacing={2}>{canAuthorArtimation(session.context, P.artimationConnectionView) ? <ArtimationTestConnectionPicker labelPrefix="Recording" value={connection} onChange={setConnection} disabled={!canRecord || mutation.busy} serviceType={read.data.detail.draft?.serviceType} />
      : <Alert severity="info">Connection View permission is required to select a recording Connection.</Alert>}
      {canRecord && <Button variant="contained" disabled={mutation.busy || !connection.connectionId || !connection.connectionVersionId || read.data.detail.draft?.runnerType !== 'Web'} onClick={() => void mutation.run(async signal => {
        const next = await writeRecording(target, recipe, null, '', { requestId: requestId.current, expectedRecipeConcurrencyToken: read.data!.detail.recipe.state.concurrencyToken, connectionId: connection.connectionId, connectionVersionId: connection.connectionVersionId }, signal)
        if (!signal.aborted) { setRecording(next); setSearch(previous => { const nextSearch = new URLSearchParams(previous); nextSearch.set('recording', next.sessionId); return nextSearch }) }
      })}>Start recording session</Button>}
      <Typography variant="body2" color="text.secondary">To recover an existing session, open its saved recording URL.</Typography></Stack>}
    {active && <><Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="h6">{active.state} · {active.actionCount} recorded actions</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Session: {active.sessionId}</Typography><Typography>{active.context.serviceType} · {active.context.cloudEnvironment} · Expires {new Date(active.context.expiresAtUtc).toLocaleString()}</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Approved hosts: {active.context.allowedHosts.join(', ')}</Typography>
      <Button onClick={() => { setRecording(null); resumed.reload() }}>Refresh session</Button></Stack></CardContent></Card>
      {active.snapshot.entries.map(entry => <Card key={entry.action.clientEventId} variant="outlined"><CardContent><Typography variant="subtitle1">{entry.action.sequence}. {actions.find(value => value.actionType === entry.action.actionType)?.label ?? entry.action.actionType}</Typography>
        <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>{entry.receipt.nodeId} · {entry.receipt.eventFingerprint}</Typography></CardContent></Card>)}
      {active.liveRequested && isRecording && <ArtimationLiveRecorderControls target={target} recipe={recipe} recording={active} actions={actions} onChange={setRecording} editable={canRecord} />}
      {isRecording && canRecord && !active.liveRequested && <Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h6">Record an authoring action</Typography>
        {!active.actionCount && <Button variant="contained" disabled={mutation.busy} onClick={() => operate("live", { expectedConcurrencyToken: active.concurrencyToken })}>Open live Web recorder</Button>}
        <TextField select label="Recorded action" value={actionType} disabled={mutation.busy} onChange={event => { setActionType(event.target.value); setValues({}) }}>{actions.map(value => <MenuItem key={value.actionType} value={value.actionType}>{value.label}</MenuItem>)}</TextField>
        {selected?.inputs.map(input => <TextField key={input.name} label={`Recorded ${input.name}`} value={values[input.name] ?? ''} required={input.required} disabled={mutation.busy} helperText={actionType === 'browser.fill' && input.name === 'value' ? 'Named variable only, for example accountName. Never enter credentials or literal form values.' : null} onChange={event => setValues(current => ({ ...current, [input.name]: event.target.value }))} />)}
        <Button disabled={mutation.busy || !selected || active.actionCount >= (read.data?.capabilities.maximumRecordingActions ?? 0) || selected.inputs.some(input => input.required && !values[input.name]?.trim())} onClick={() => {
          const inputs = Object.fromEntries(selected!.inputs.filter(input => values[input.name]).map(input => [input.name, actionType === 'browser.fill' && input.name === 'value' ? { $ref: `variables.${values[input.name].trim()}` } : values[input.name]]))
          operate('actions', { expectedConcurrencyToken: active.concurrencyToken, action: { clientEventId: crypto.randomUUID(), sequence: active.actionCount + 1, actionType, inputsJson: JSON.stringify(inputs) } })
        }}>Record action</Button></Stack></CardContent></Card>}
      <Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap' }}>{isRecording && canRecord && <Button disabled={mutation.busy || !active.actionCount} onClick={() => operate('complete', { expectedConcurrencyToken: active.concurrencyToken })}>Complete recording</Button>}
        {isRecording && editable && <Button color="warning" disabled={mutation.busy} onClick={() => operate('cancel', { expectedConcurrencyToken: active.concurrencyToken })}>Cancel recording</Button>}
        {active.state === 'Completed' && active.compiledRecipeJson && editable && <Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
          const detail = await readRecipeDetail(target, recipe, signal)
          if (!detail.draft || detail.recipe.state.concurrencyToken !== active.context.draftConcurrencyToken) throw new Error('Draft changed')
          await authoringWrite(target, 'recipes', recipe, 'draft/checkpoint', { expectedConcurrencyToken: detail.recipe.state.concurrencyToken, draft: { ...detail.draft, schemaVersion: 2, recipeJson: active.compiledRecipeJson } }, signal, 'put')
          if (!signal.aborted) { setNotice('The completed recording is saved in the Recipe draft. Validate it before publication.'); read.reload() }
        })}>Use recorded graph in Recipe</Button>}</Stack>
    </>}
    <ReferenceGallery target={target} recipe={recipe} recording={active ?? null} maximumBytes={read.data?.capabilities.maximumReferenceImageBytes ?? 0} editable={Boolean(canRecord && isRecording)} />
    {notice && <Alert severity="success">{notice}</Alert>}{mutation.message && <Alert severity="error">{mutation.message}</Alert>}
  </Stack>
}
function ReferenceGallery({ target, recipe, recording, maximumBytes, editable }: { target: string; recipe: string; recording: RecordingState | null; maximumBytes: number; editable: boolean }) {
  const [skip, setSkip] = useState(0); const [node, setNode] = useState(''); const [file, setFile] = useState<File | null>(null); const [admitted, setAdmitted] = useState<ReferenceImage | null>(null)
  const loader = useCallback((owner: string, signal: AbortSignal) => readReferenceImages(owner, recipe, signal, skip), [recipe, skip])
  const read = useArtimationRead(loader, true, `${recipe}:${skip}`); const mutation = useAuthoringMutation()
  return <Stack spacing={2}><Typography variant="h6">Immutable reference images</Typography><AuthoringReadState {...read} />
    {read.data?.length === 0 && <Alert severity="info">No reference images are stored for this Recipe.</Alert>}
    {editable && recording && <Stack spacing={2}><TextField select label="Reference image recorded node" value={node} onChange={event => setNode(event.target.value)} disabled={mutation.busy}>{recording.snapshot.entries.map(entry => <MenuItem key={entry.receipt.nodeId} value={entry.receipt.nodeId}>{entry.receipt.nodeId}</MenuItem>)}</TextField>
      <Button component="label" disabled={mutation.busy}>Choose redacted PNG reference<input hidden type="file" accept="image/png" onChange={event => { setFile(event.target.files?.[0] ?? null); event.target.value = '' }} /></Button>
      {file && <Typography variant="body2">{file.name} · {file.size} bytes</Typography>}
      <Button disabled={mutation.busy || !file || !node || file.size > maximumBytes} onClick={() => void mutation.run(async signal => {
        await uploadReferenceImage(target, recipe, recording, node, file!, maximumBytes, signal, setAdmitted)
        if (!signal.aborted) { setFile(null); setAdmitted(null); read.reload() }
      })}>Upload immutable reference</Button>
      <Typography variant="body2" color="text.secondary">Reference images are authoring assets. Redact sensitive fields before upload; they are separate from compliance evidence.</Typography></Stack>}
    {admitted && <Alert severity="warning" action={<Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
      await apiClient.post(recipeAssetPath(target, recipe, `/reference-images/${admitted.imageVersionId}/abort`), { expectedConcurrencyToken: admitted.concurrencyToken }, { signal })
      if (!signal.aborted) { setAdmitted(null); read.reload() }
    })}>Abort pending upload</Button>}>Image admission is stored. Complete the upload or abort it before finishing the recording.</Alert>}
    {read.data?.map(image => <ReferenceCard key={image.imageVersionId} target={target} recipe={recipe} image={image} reload={read.reload} editable={editable} />)}
    {read.data && <Stack direction="row" sx={{ gap: 2 }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 50))}>Previous images</Button><Button disabled={read.data.length < 50} onClick={() => setSkip(skip + 50)}>Next images</Button></Stack>}
    {mutation.message && <Alert severity="error">{mutation.message}</Alert>}
  </Stack>
}
function ReferenceCard({ target, recipe, image, reload, editable }: { target: string; recipe: string; image: ReferenceImage; reload: () => void; editable: boolean }) {
  const [preview, setPreview] = useState<string | null>(null); const url = useRef<string | null>(null); const mutation = useAuthoringMutation()
  useEffect(() => () => { if (url.current) URL.revokeObjectURL(url.current) }, [])
  return <Card variant="outlined"><CardContent><Stack spacing={1}><Typography>{image.version.nodeId} · {image.state} · {image.version.width} × {image.version.height}</Typography>
    <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Version: {image.imageVersionId}</Typography>
    {image.state === 'Ready' && <Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
      const blob = await downloadReferenceImage(target, recipe, image, signal)
      if (!signal.aborted) { if (url.current) URL.revokeObjectURL(url.current); url.current = URL.createObjectURL(blob); setPreview(url.current) }
    })}>Preview verified reference</Button>}
    {preview && <Box component="img" alt={`Reference for ${image.version.nodeId}`} src={preview} sx={{ width: '100%', maxHeight: 400, objectFit: 'contain' }} />}
    {editable && ['Created','Uploading','Completing'].includes(image.state) && <Button disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
      await apiClient.post(recipeAssetPath(target, recipe, `/reference-images/${image.imageVersionId}/abort`), { expectedConcurrencyToken: image.concurrencyToken }, { signal })
      if (!signal.aborted) reload()
    })}>Abort image upload</Button>}{mutation.message && <Alert severity="error">{mutation.message}</Alert>}
  </Stack></CardContent></Card>
}

export function ArtifactRecorder({ recipeId, onBack }: { recipeId: string; onBack: () => void }) {
  const session = useArtySession()
  if (!canAuthorArtimation(session.context, P.artimationAutomationView)) return <Alert severity="info">Recording requires authorized Recipe owner access.</Alert>
  return <Recorder key={`${artimationSessionStamp(session)}:${recipeId}`} recipe={recipeId} onBack={onBack} />
}