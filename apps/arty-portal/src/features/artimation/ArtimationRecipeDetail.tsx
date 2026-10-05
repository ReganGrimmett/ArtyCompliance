import ArtifactRecipeWizard, { type ArtifactRecipeContext } from './ArtifactRecipeWizard'
import ArtimationRecipeTestControls from './ArtimationRecipeTestControls'
import { useRecipeAutosave } from './useRecipeAutosave'
import ArtimationWorkflowDesigner from './ArtimationWorkflowDesigner'
import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { authoringWrite, readRecipeDetail, readRecipeVersions, type RecipeDetail, type RecipeDraft } from '../../services/api/artimationAuthoring'
import { artimationRoot, artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtimationRecipeDetailPage() {
  const session = useArtySession(); const { recipeId } = useParams()
  if (!recipeId || !canAuthorArtimation(session.context, P.artimationAutomationView)) return <Alert severity="info">Recipe details require the direct source owner workspace.</Alert>
  return <Detail key={`${artimationSessionStamp(session)}:${recipeId}`} id={recipeId} />
}
function Detail({ id }: { id: string }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readRecipeDetail(target, id, signal), [id])
  const read = useArtimationRead(loader, true, id)
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/recipes`} sx={{ alignSelf: 'flex-start' }}>Back to Recipes</Button>
    <AuthoringReadState {...read} />{read.data && <ArtimationRecipeEditor key={read.data.recipe.state.concurrencyToken} detail={read.data} reload={read.reload} />}</Stack>
}
export function ArtimationRecipeEditor({ detail, reload, artifactContext, publishedBase }: { detail: RecipeDetail; reload: () => void; artifactContext?: ArtifactRecipeContext; publishedBase?: RecipeDraft }) {
  const session = useArtySession(); const state = detail.recipe.state
  const [draft, setDraft] = useState<RecipeDraft>(detail.draft ?? publishedBase ?? { name: artifactContext?.detail.artifact.name ?? detail.recipe.name, description: null, schemaVersion: 2,
    runnerType: 'Web', serviceType: '', recipeJson: '', supportedCloudEnvironments: [], destinationHosts: [] })
  const [graphInputsValid, setGraphInputsValid] = useState(true)
  const [valid, setValid] = useState(Boolean(publishedBase && !detail.draft)); const [notice, setNotice] = useState<string | null>(null)
  const [historySkip, setHistorySkip] = useState(0)
  const mutation = useAuthoringMutation()
  const historyLoader = useCallback((target: string, signal: AbortSignal) => readRecipeVersions(target, state.id, signal, historySkip), [state.id, historySkip])
  const history = useArtimationRead(historyLoader, !artifactContext, JSON.stringify([state.id, historySkip]))
  const editable = artifactContext?.editable !== false && state.status !== 'Retired' && canAuthorArtimation(session.context, P.artimationAutomationEdit)
  const autosave = useRecipeAutosave(session.context!.targetOrganizationId, state.id, state.concurrencyToken, detail.draft ?? publishedBase ?? null, draft, editable && !mutation.busy, Boolean(publishedBase && !detail.draft))
  const change = <K extends keyof RecipeDraft>(field: K, value: RecipeDraft[K]) => { setDraft(current => ({ ...current, [field]: value })); setValid(false); setNotice(null) }
  const write = (action: string, body: unknown, method: 'post' | 'put' = 'post') => void mutation.run(async signal => {
    await authoringWrite(session.context!.targetOrganizationId, 'recipes', state.id, action, body, signal, method)
    if (!signal.aborted) reload()
  })
  const validate = () => void mutation.run(async signal => {
    if (!autosave.hasDraft || !autosave.saved || autosave.saving || !graphInputsValid || !canAuthorArtimation(session.context, P.artimationValidationManage)) return
    const result = await authoringWrite<{ valid: boolean }>(session.context!.targetOrganizationId, 'recipes', state.id, 'validate', { expectedConcurrencyToken: autosave.token, draft }, signal)
    if (!signal.aborted) { setValid(result.valid); setNotice(result.valid ? 'The current draft passed server validation.' : 'The current draft did not pass server validation.') }
  })
  if (artifactContext) return <ArtifactRecipeWizard context={artifactContext} detail={detail} draft={draft} editable={editable} busy={mutation.busy}
    change={change} setGraphInputsValid={setGraphInputsValid} token={autosave.token} saved={autosave.saved} saving={autosave.saving} valid={valid} publishedBaseline={!autosave.hasDraft && Boolean(publishedBase)} graphValid={graphInputsValid}
    error={autosave.error ?? mutation.message} notice={notice} save={autosave.flush} validate={validate} reload={reload}
    publish={() => { if (autosave.hasDraft && valid && autosave.saved && !autosave.saving && graphInputsValid && canAuthorArtimation(session.context, P.artimationAutomationPublish)) write('publish', { expectedConcurrencyToken: autosave.token }) }} />
  return <Stack spacing={3}>
    <Stack><Typography variant="h6">{detail.recipe.name}</Typography><Typography color="text.secondary">{state.key} · {state.status}</Typography></Stack>
    <Stack spacing={2}><TextField label="Recipe name" value={draft.name} disabled={!editable || mutation.busy} onChange={event => change('name', event.target.value)} />
      <TextField multiline label="Description" value={draft.description ?? ''} disabled={!editable || mutation.busy} onChange={event => change('description', event.target.value || null)} />
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}><TextField select fullWidth label="Runner type" value={draft.runnerType} disabled={!editable || mutation.busy} onChange={event => change('runnerType', event.target.value)}>
        <MenuItem value="Web">Web</MenuItem><MenuItem value="Windows">Windows</MenuItem></TextField>
        <TextField fullWidth label="Service type" value={draft.serviceType} disabled={!editable || mutation.busy} onChange={event => change('serviceType', event.target.value)} /></Stack>
      <TextField label="Supported cloud environments" helperText="Separate environment keys with commas." value={draft.supportedCloudEnvironments.join(', ')} disabled={!editable || mutation.busy} onChange={event => change('supportedCloudEnvironments', event.target.value.split(',').map(value => value.trim()).filter(Boolean))} />
      <TextField label="Destination hosts" helperText="Allowed destination hostnames, separated with commas." value={draft.destinationHosts.join(', ')} disabled={!editable || mutation.busy} onChange={event => change('destinationHosts', event.target.value.split(',').map(value => value.trim()).filter(Boolean))} />
      <TextField multiline minRows={12} label="Advanced Recipe JSON" value={draft.recipeJson} disabled={!editable || mutation.busy} onChange={event => change('recipeJson', event.target.value)} slotProps={{ input: { sx: { fontFamily: 'monospace', fontSize: '0.95rem' } } }} />
    </Stack>
    <ArtimationWorkflowDesigner text={draft.recipeJson} onChange={value => change('recipeJson', value)} runnerType={draft.runnerType} serviceType={draft.serviceType} editable={editable && !mutation.busy} onValidityChange={setGraphInputsValid} />
    <Typography variant="body2" role="status" color="text.secondary">{autosave.saving ? 'Saving server checkpoint' : autosave.saved ? 'Server checkpoint saved' : 'Unsaved authoring changes'}</Typography>
    {autosave.error && <Alert severity="warning" action={<Button color="inherit" onClick={reload}>Reload server version</Button>}>{autosave.error}</Alert>}
    {mutation.message && <Alert severity="error" action={<Button color="inherit" onClick={reload}>Reload server version</Button>}>{mutation.message}</Alert>}
    {notice && <Alert severity="success">{notice}</Alert>}
    <Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap' }}>
      {editable && <Button variant="contained" disabled={mutation.busy || autosave.saving} onClick={() => void autosave.flush()}>Save draft</Button>}
      {canAuthorArtimation(session.context, P.artimationValidationManage) && state.status !== 'Retired' && <Button disabled={mutation.busy || autosave.saving || !autosave.saved || !graphInputsValid} onClick={() => void mutation.run(async signal => {
        const result = await authoringWrite<{ valid: boolean }>(session.context!.targetOrganizationId, 'recipes', state.id, 'validate', { expectedConcurrencyToken: autosave.token, draft }, signal)
        if (!signal.aborted) { setValid(result.valid); setNotice(result.valid ? 'The current draft passed server validation.' : null) }
      })}>Validate</Button>}
      {canAuthorArtimation(session.context, P.artimationAutomationPublish) && state.status !== 'Retired' && <Button disabled={mutation.busy || autosave.saving || !valid || !autosave.saved || !graphInputsValid} onClick={() => write('publish', { expectedConcurrencyToken: autosave.token })}>Publish saved draft</Button>}
      {canAuthorArtimation(session.context, P.artimationAutomationDeactivate) && state.status !== 'Retired' && <Button color="warning" disabled={mutation.busy || autosave.saving} onClick={() => write('retire', { expectedConcurrencyToken: autosave.token })}>Retire Recipe</Button>}
    </Stack>
    {canAuthorArtimation(session.context, P.artimationValidationTest) && draft.runnerType === 'Web' && <Button component={Link} disabled={!autosave.saved || autosave.saving} to={`${artimationRoot}/recipes/${state.id}/recording`}>Open recording and reference images</Button>}
    <ArtimationRecipeTestControls recipeId={state.id} token={autosave.token} recipeJson={draft.recipeJson} serviceType={draft.serviceType} ready={autosave.saved && !autosave.saving && graphInputsValid} retired={state.status === 'Retired'} />
    <Typography variant="h6">Immutable version history</Typography><AuthoringReadState {...history} />
    {history.data?.totalCount === 0 && <Alert severity="info">This Recipe has no published versions.</Alert>}
    {history.data?.items.map(version => <Card variant="outlined" key={version.version.artimationVersionId}><CardContent>
      <Typography>Version {version.version.versionNumber} · {new Date(version.publishedAtUtc).toLocaleString()}</Typography>
      <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Fingerprint: {version.version.fingerprint}</Typography>
      <TextField fullWidth multiline minRows={3} label={`Version ${version.version.versionNumber} Recipe`} value={version.recipe.recipeJson} slotProps={{ input: { readOnly: true } }} sx={{ mt: 2 }} />
    </CardContent></Card>)}
    {history.data && <Stack direction="row" sx={{ gap: 2 }}><Button disabled={!historySkip} onClick={() => setHistorySkip(Math.max(0, historySkip - 25))}>Previous versions</Button>
      <Button disabled={historySkip + history.data.items.length >= history.data.totalCount} onClick={() => setHistorySkip(historySkip + 25)}>Next versions</Button></Stack>}
  </Stack>
}
