import ArtifactCollectionConnectionPanel from '../../../artimation/ArtifactCollectionConnectionPanel'
import { useCallback, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle, Divider, MenuItem, Stack, TextField, Typography } from '@mui/material'
import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import LinkRoundedIcon from '@mui/icons-material/LinkRounded'
import CalendarMonthRoundedIcon from '@mui/icons-material/CalendarMonthRounded'
import ShieldOutlinedIcon from '@mui/icons-material/ShieldOutlined'
import PlayCircleOutlineRoundedIcon from '@mui/icons-material/PlayCircleOutlineRounded'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'
import HelpOutlineRoundedIcon from '@mui/icons-material/HelpOutlineRounded'
import ChecklistRoundedIcon from '@mui/icons-material/ChecklistRounded'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../../../auth/permissions'
import type { OrganizationArtifactDetail } from '../../../../services/api/organizationArtifacts'
import { readSchedules } from '../../../../services/api/artimationSchedules'
import { readRecipeDetail, readRecipeList, readRecipeVersions } from '../../../../services/api/artimationAuthoring'
import { createArtifactRecipe, readArtifactAutomationExperience, saveArtifactAutomationExperience, type ArtifactAutomationPublicationReceipt, type ArtifactAutomationExperience as Checkpoint } from '../../../../services/api/artifactAutomationExperience'
import { artimationRoot, artimationSessionStamp, canAuthorArtimation } from '../../../artimation/artimationWorkspaceModel'
import { useArtimationRead } from '../../../artimation/useArtimationRead'
import { useAuthoringMutation } from '../../../artimation/useAuthoringMutation'
import { AuthoringReadState } from '../../../artimation/ArtimationAuthoringShared'
import { ArtimationRecipeEditor } from '../../../artimation/ArtimationRecipeDetail'
import { ArtifactConnectionConfiguration } from '../../../artimation/ArtimationConnectionsPage'
import { ArtifactScheduleConfiguration } from '../../../artimation/ArtimationSchedulesPage'
import ArtifactAutomationRunHistory from '../../../artimation/ArtifactAutomationRunHistory'
import ArtifactAutomationDashboard from '../../../artimation/ArtifactAutomationDashboard'
const artifactAutomationSteps = ['Details', 'Builder', 'Validation and Schedule', 'Review and Activate'] as const
const panel = { borderRadius: '12px', boxShadow: 'none', minWidth: 0 }
function SetupCard({ icon, title, value, description, onClick }: { icon: React.ReactNode; title: string; value: string; description: string; onClick?: () => void }) {
  return <Card variant="outlined" sx={panel}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
    <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center' }}><Box sx={{ bgcolor: 'action.hover', color: 'primary.main', borderRadius: '8px', p: 1.25, display: 'flex' }}>{icon}</Box>
      <Box sx={{ flex: 1, minWidth: 0 }}><Typography variant="subtitle2" sx={{ fontWeight: 750 }}>{title}</Typography><Typography sx={{ fontWeight: 650, mt: .4 }}>{value}</Typography><Typography variant="body2" color="text.secondary">{description}</Typography></Box>
      {onClick && <Button aria-label={`Configure ${title}`} onClick={onClick} sx={{ minWidth: 28, p: .5 }}>›</Button>}
    </Stack></CardContent></Card>
}
export default function ArtifactAutomationExperience({ detail, pendingReview = false, onReload }: { detail: OrganizationArtifactDetail; pendingReview?: boolean; onReload?: () => void }) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || session.context?.targetOrganizationId !== detail.artifact.ownerOrganizationId) return <Stack direction="row" spacing={2} role="status"><CircularProgress size={24} />Verifying Artifact automation context</Stack>
  if (!session.context.permissions.includes(P.artimationAutomationView)) return <Alert severity="info">Automation viewing permission is required for this Artifact.</Alert>
  return <Experience key={`${stamp}:${detail.artifact.artifactId}`} detail={detail} pendingReview={pendingReview} onReload={onReload} />
}
function Experience({ detail, pendingReview = false, onReload }: { detail: OrganizationArtifactDetail; pendingReview?: boolean; onReload?: () => void }) {
  const session = useArtySession(); const artifact = detail.artifact; const target = session.context!.targetOrganizationId
  const loader = useCallback((owner: string, signal: AbortSignal) => readArtifactAutomationExperience(owner, artifact.artifactId, signal), [artifact.artifactId])
  const read = useArtimationRead(loader, true, artifact.artifactId)
  const scheduleLoader = useCallback((owner: string, signal: AbortSignal) => readSchedules(owner, signal, 0, '', '', artifact.artifactId), [artifact.artifactId])
  const schedules = useArtimationRead(scheduleLoader, true, artifact.artifactId)
  const [checkpoint, setCheckpoint] = useState<Checkpoint | null>(null); const [configure, setConfigure] = useState(false)
  const [operationPanel, setOperationPanel] = useState<'connections' | 'schedules' | null>(null)
  const [guidance, setGuidance] = useState(false); const [readOnlyStep, setReadOnlyStep] = useState<number | null>(null); const mutation = useAuthoringMutation()
  const current = checkpoint ?? read.data
  const editable = !pendingReview && !artifact.isArchived && !artifact.isDeleted && canAuthorArtimation(session.context, P.artimationAutomationEdit) && session.context!.permissions.includes(P.artifactUpload)
  const persist = async (recipeId: string | null, wizardStep: number) => {
    if (!editable) { setReadOnlyStep(wizardStep); return }
    await mutation.run(async signal => {
      const receipt = await saveArtifactAutomationExperience(target, artifact.artifactId, artifact.concurrencyToken, current?.concurrencyToken ?? null, { recipeId, wizardStep }, signal)
      if (!signal.aborted) setCheckpoint(receipt)
    })
  }
  if (read.loading) return <Stack direction="row" spacing={2} role="status"><CircularProgress size={24} />Loading automation configuration</Stack>
  return <Stack spacing={1.5}>
    <AuthoringReadState {...read} />
    {pendingReview && <Alert severity="info">The Artifact is pending approval. Complete its review before editing automation configuration.</Alert>}
    {mutation.message && <Alert severity="warning" action={<Button color="inherit" onClick={() => { setCheckpoint(null); read.reload() }}>Reload configuration</Button>}>{mutation.message}</Alert>}
    {current && !configure && !detail.configuration?.artimationVersionId && <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', lg: 'minmax(0, 1.6fr) minmax(320px, 1fr)' } }}>
      <Card variant="outlined" sx={panel}><CardContent sx={{ p: { xs: 2, md: 2.25 }, '&:last-child': { pb: 2.25 } }}><Stack spacing={1.5}>
        <Stack direction="row" spacing={2}><Box sx={{ bgcolor: 'action.hover', p: 1.5, color: 'primary.main', borderRadius: '8px', display: 'flex', alignItems: 'center' }}><SettingsRoundedIcon fontSize="large" /></Box><Box><Typography variant="h5" sx={{ fontWeight: 800 }}>Automation Setup</Typography><Typography color="text.secondary" variant="body2">Configure and manage automated collection for this Organization Artifact. These settings define how Artimation collects, validates, and processes its evidence.</Typography></Box></Stack>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2,minmax(0,1fr))' }, gap: 1.5 }}>
          <SetupCard icon={<DescriptionOutlinedIcon fontSize="large" />} title="Recipe Binding" value={detail.configuration?.artimationVersionId ? 'Configured' : 'Not configured'} description={detail.configuration?.artimationVersionId ? 'An immutable published Recipe version is bound' : current.draft.recipeId ? 'A saved Recipe draft is selected' : 'No automation recipe selected'} onClick={editable ? () => setConfigure(true) : undefined} />
          <SetupCard icon={<LinkRoundedIcon fontSize="large" />} title="Authentication Source" value={detail.configuration?.integrationConnectionId ? 'Saved default' : 'Automatic resolution'} description='Choose the saved sign-in context used for this Artifact; compatible collections can share one verified sign-in' onClick={session.context!.permissions.includes(P.artimationConnectionView) ? () => setOperationPanel('connections') : undefined} />
          <SetupCard icon={<CalendarMonthRoundedIcon fontSize="large" />} title="Schedule" value={schedules.error ? 'Unable to verify' : schedules.loading ? 'Verifying' : schedules.data?.totalCount ? `${schedules.data.totalCount} governed Schedule(s)` : 'Not configured'} description={schedules.data?.items[0] ? `${schedules.data.items[0].version.name} · ${schedules.data.items[0].status}` : 'No collection schedule defined'} onClick={() => setOperationPanel('schedules')} />
          <SetupCard icon={<ShieldOutlinedIcon fontSize="large" />} title="Validation Policy" value="Recipe governed" description="Validation is defined by the saved Recipe and server policy" onClick={editable ? () => { setConfigure(true); void persist(current.draft.recipeId, 2) } : undefined} />
        </Box>
        <SetupCard icon={<PlayCircleOutlineRoundedIcon fontSize="large" />} title="Last Test Run" value={current.draft.recipeId ? 'View saved Recipe tests' : 'Not run yet'} description={current.draft.recipeId ? 'Open configuration to inspect verified test receipts' : 'No selected Recipe test history is available'} onClick={current.draft.recipeId ? () => { setConfigure(true); void persist(current.draft.recipeId, 2) } : undefined} />
        <Alert severity="info" variant="outlined">Connector credentials, immutable recipe/version selection, ordered collection steps, validation, retry policy, and execution remain governed by Artimation.</Alert>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
          {editable && <Button fullWidth variant="contained" startIcon={<SettingsRoundedIcon />} onClick={() => setConfigure(true)}>Configure Automation</Button>}
          <Button fullWidth variant="outlined" component={Link} to={artimationRoot}>Open in Artimation</Button>
          <Button fullWidth variant="outlined" onClick={() => setGuidance(value => !value)}>View Guidance</Button>
        </Stack>
        {!editable && <Alert severity="info">Configuration requires Artifact management and Automation edit permissions in the direct owner workspace.</Alert>}
      </Stack></CardContent></Card>
      <Card variant="outlined" sx={panel}><CardContent sx={{ p: { xs: 2, md: 2.25 }, '&:last-child': { pb: 2.25 } }}><Stack spacing={1.5}>
        <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center' }}><ChecklistRoundedIcon color="primary" fontSize="large" /><Box><Typography variant="h5" sx={{ fontWeight: 800 }}>Automation Setup Roadmap</Typography><Typography color="text.secondary" variant="body2">Follow these steps to configure and activate automation for this Artifact.</Typography></Box></Stack>
        {artifactAutomationSteps.map((name, index) => <Stack direction="row" spacing={2} key={name} sx={{ py: .7 }}><Box sx={{ flexShrink: 0, width: 36, height: 36, borderRadius: '50%', display: 'grid', placeItems: 'center', bgcolor: index === 0 ? 'primary.main' : 'action.hover', color: index === 0 ? 'primary.contrastText' : 'text.primary', fontWeight: 750 }}>{index + 1}</Box><Box><Typography sx={{ fontWeight: 750 }}>{index === 0 ? 'Basic Details' : name}</Typography><Typography color="text.secondary" variant="body2">{['Review Artifact details, collection goal, scope and categories.', 'Add and order collection steps using drag and drop.', 'Set validation policy and schedule settings.', 'Review the exact configuration and activate governed collection.'][index]}</Typography></Box></Stack>)}
        <Divider /><Box sx={{ bgcolor: 'action.hover', borderRadius: '8px', p: 2.5 }}><Stack direction="row" spacing={2}><HelpOutlineRoundedIcon color="primary" fontSize="large" /><Box><Typography color="primary" sx={{ fontWeight: 800 }}>Need Help?</Typography><Typography color="text.secondary" variant="body2" sx={{ my: 1 }}>View configuration guidance or contact your administrator for approved Connection and runner access.</Typography><Button endIcon={<ArrowForwardRoundedIcon />} onClick={() => setGuidance(value => !value)}>Open Documentation</Button></Box></Stack></Box>
      </Stack></CardContent></Card>
    </Box>}

    {current && !configure && <ArtifactAutomationRunHistory artifactId={artifact.artifactId} dashboard={detail.configuration?.artimationVersionId ? runtime => <ArtifactAutomationDashboard detail={detail} runtime={runtime} schedules={schedules} editable={editable} configure={step => { setConfigure(true); void persist(current.draft.recipeId, step) }} connections={() => setOperationPanel('connections')} scheduleSettings={() => setOperationPanel('schedules')} /> : undefined} />}
    <Dialog open={operationPanel !== null} onClose={() => { setOperationPanel(null); schedules.reload() }} fullWidth maxWidth="lg"><DialogTitle>{operationPanel === 'connections' ? 'Artifact Authentication Source' : 'Artifact Schedules'}</DialogTitle><DialogContent>{operationPanel === 'connections' ? <><ArtifactCollectionConnectionPanel artifactId={artifact.artifactId} editable={editable} onSaved={() => { setCheckpoint(null); read.reload(); onReload?.() }} /><ArtifactConnectionConfiguration /></> : operationPanel === 'schedules' ? <ArtifactScheduleConfiguration artifactId={artifact.artifactId} definitionId={artifact.artifactDefinitionId ?? ''} versionId={artifact.artifactDefinitionVersionId ?? ''} /> : null}</DialogContent><DialogActions><Button onClick={() => { setOperationPanel(null); schedules.reload() }}>Close Artifact settings</Button></DialogActions></Dialog>
    {guidance && <Alert severity="info">Choose an owned Recipe, configure only server-approved actions, save and validate its checkpoint, and click Test Run to use approved saved settings automatically. Publishing creates an immutable Recipe version. Activation additionally requires an exact published Artifact automation binding and an authorized schedule or manual collection request.</Alert>}
    {current && configure && <RecipeConfiguration detail={detail} checkpoint={!editable && readOnlyStep !== null ? { ...current, draft: { ...current.draft, wizardStep: readOnlyStep } } : current} editable={editable} busy={mutation.busy} persist={persist} onCreated={setCheckpoint} exit={() => setConfigure(false)} onPublished={receipt => { setCheckpoint(receipt.checkpoint); setConfigure(false); onReload?.() }} />}
  </Stack>
}
function RecipeConfiguration({ detail, checkpoint, editable, busy, persist, onCreated, exit, onPublished }: { detail: OrganizationArtifactDetail; checkpoint: Checkpoint; editable: boolean; busy: boolean; persist: (recipe: string | null, step: number) => Promise<void>; onCreated: (checkpoint: Checkpoint) => void; exit: () => void; onPublished: (receipt: ArtifactAutomationPublicationReceipt) => void }) {
  const session = useArtySession(); const [query, setQuery] = useState(''); const [skip, setSkip] = useState(0); const mutation = useAuthoringMutation()

  const selected = checkpoint.draft.recipeId ?? ''
  const ownerRead = canAuthorArtimation(session.context, P.artimationAutomationView)
  const listLoader = useCallback((target: string, signal: AbortSignal) => readRecipeList(target, signal, skip, query), [skip, query])
  const inventory = useArtimationRead(listLoader, ownerRead && !selected, JSON.stringify([skip, query]))
  const loader = useCallback((target: string, signal: AbortSignal) => readRecipeDetail(target, selected, signal), [selected])
  const recipe = useArtimationRead(loader, ownerRead && Boolean(selected), selected)
  const publishedNumber = recipe.data?.recipe.state.currentPublishedVersionNumber ?? null
  const publishedLoader = useCallback((target: string, signal: AbortSignal) => readRecipeVersions(target, selected, signal), [selected])
  const published = useArtimationRead(publishedLoader, ownerRead && Boolean(selected) && Boolean(publishedNumber) && recipe.data?.draft === null,
    JSON.stringify([selected, publishedNumber, recipe.data?.recipe.state.concurrencyToken]))
  const publishedBase = published.data?.items.find(item => item.version.artimationDefinitionId === selected && item.version.versionNumber === publishedNumber)?.recipe
  return <Stack spacing={1.5}>
    {!selected && <Card variant="outlined" sx={panel}><CardContent><Stack spacing={1.5}><Typography variant="h6">Choose a Recipe for {detail.artifact.name}</Typography>
      <Typography color="text.secondary">Published bindings remain immutable. This choice checkpoints an owned authoring draft without changing execution authority.</Typography>
      <TextField label="Search Recipes" value={query} onChange={event => { setQuery(event.target.value); setSkip(0) }} />
      <AuthoringReadState {...inventory} /><TextField select label="Recipe draft" value="" disabled={!editable || busy} onChange={event => void persist(event.target.value, 0)}><MenuItem value="" disabled>Select an owned Recipe</MenuItem>{inventory.data?.items.filter(item => item.state.status !== 'Retired').map(item => <MenuItem key={item.state.id} value={item.state.id}>{item.name} · {item.state.status}</MenuItem>)}</TextField>
      {inventory.data && <Stack direction="row" spacing={1}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous Recipes</Button><Button disabled={skip + inventory.data.items.length >= inventory.data.totalCount} onClick={() => setSkip(skip + 25)}>Next Recipes</Button><Chip label={`${inventory.data.totalCount} Recipes`} /></Stack>}
      {editable && <Button variant="contained" disabled={busy || mutation.busy} onClick={() => void mutation.run(async signal => {
        const result = await createArtifactRecipe(session.context!.targetOrganizationId, detail.artifact.artifactId,
          detail.artifact.concurrencyToken, checkpoint.concurrencyToken, signal)
        if (!signal.aborted) onCreated(result)
      })}>Create Recipe for this Artifact</Button>}
      {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}<Button onClick={exit}>Back to Automation Setup</Button>
    </Stack></CardContent></Card>}
    {!ownerRead && <Alert severity="info">Recipe editing is available only in its authorized direct source-owner workspace.</Alert>}
    {selected && <><AuthoringReadState {...recipe} />{recipe.data?.draft === null && publishedNumber && <><AuthoringReadState {...published} />{!published.loading && !published.error && published.data && !publishedBase && <Alert severity="warning">The exact published Recipe version could not be resolved. Reload before continuing.</Alert>}</>}{recipe.data && (recipe.data.draft || !publishedNumber || publishedBase) && <ArtimationRecipeEditor publishedBase={publishedBase} key={`${selected}:${recipe.data.recipe.state.concurrencyToken}`} detail={recipe.data} reload={recipe.reload}
      artifactContext={{ detail, editable, configurationToken: checkpoint.concurrencyToken, onPublished, step: checkpoint.draft.wizardStep, changeStep: step => void persist(selected, step), exit }} />}</>}
  </Stack>
}
