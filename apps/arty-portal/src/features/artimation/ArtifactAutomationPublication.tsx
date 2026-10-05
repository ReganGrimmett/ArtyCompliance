import { useCallback, useState } from 'react'
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readRecipeVersions } from '../../services/api/artimationAuthoring'
import { publishArtifactAutomationBinding, type ArtifactAutomationPublicationReceipt } from '../../services/api/artifactAutomationExperience'
import { canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtifactAutomationPublication({ artifactId, artifactToken, configurationToken, recipeId, boundVersionId,
  disabled, onPublished }: { artifactId: string; artifactToken: string; configurationToken: string | null; recipeId: string;
  boundVersionId: string | null; disabled: boolean; onPublished: (receipt: ArtifactAutomationPublicationReceipt) => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId
  const [skip, setSkip] = useState(0); const [versionId, setVersionId] = useState(''); const [confirm, setConfirm] = useState(false)
  const loader = useCallback((owner: string, signal: AbortSignal) => readRecipeVersions(owner, recipeId, signal, skip), [recipeId, skip])
  const read = useArtimationRead(loader, true, JSON.stringify([recipeId, skip])); const mutation = useAuthoringMutation()
  const allowed = canAuthorArtimation(session.context, P.artimationAutomationPublish) &&
    [P.artifactUpload, P.frameworkManage, P.frameworkPublish].every(permission => session.context!.permissions.includes(permission))
  const selected = read.data?.items.find(item => item.version.artimationVersionId === versionId && item.version.artimationDefinitionId === recipeId)
  const publish = () => void mutation.run(async signal => {
    if (!allowed || disabled || !configurationToken || !selected) return
    const receipt = await publishArtifactAutomationBinding(target, artifactId, artifactToken, configurationToken,
      recipeId, selected.version.artimationVersionId, signal)
    if (!signal.aborted) { setConfirm(false); onPublished(receipt) }
  })
  return <Stack spacing={1.5}>
    <Typography variant="subtitle2" sx={{ fontWeight: 750 }}>Immutable Recipe Binding</Typography>
    <Typography variant="body2" color="text.secondary">Choose a published version for this Artifact. Publishing the binding preserves historical evidence and enables governed collection configuration; it does not start a run or schedule.</Typography>
    <AuthoringReadState {...read} />
    <TextField select fullWidth label="Published Recipe version" value={selected ? versionId : ''} disabled={disabled || mutation.busy || !allowed} onChange={event => { setVersionId(event.target.value); setConfirm(false) }}>
      <MenuItem value="" disabled>Select an exact published version</MenuItem>
      {read.data?.items.filter(item => item.version.artimationDefinitionId === recipeId).map(item => <MenuItem key={item.version.artimationVersionId} value={item.version.artimationVersionId}>Version {item.version.versionNumber} · {item.recipe.name}{item.version.artimationVersionId === boundVersionId ? ' · Currently bound' : ''}</MenuItem>)}
    </TextField>
    {read.data && !read.data.items.length && <Alert severity="info">Validate and publish the saved Recipe before binding it to this Artifact.</Alert>}
    {read.data && <Stack direction="row" spacing={1}><Button disabled={!skip || mutation.busy} onClick={() => { setVersionId(''); setSkip(Math.max(0, skip - 25)) }}>Previous versions</Button><Button disabled={skip + read.data.items.length >= read.data.totalCount || mutation.busy} onClick={() => { setVersionId(''); setSkip(skip + 25) }}>Next versions</Button></Stack>}
    {!allowed && <Alert severity="info">Artifact upload, Automation publish and framework manage/publish permissions are required in the direct owner workspace.</Alert>}
    {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
    {boundVersionId && <Alert severity="success">An immutable Recipe version is bound to this Artifact. Execution readiness remains governed separately.</Alert>}
    <Button variant="contained" disabled={disabled || mutation.busy || !allowed || !configurationToken || !selected} onClick={() => setConfirm(true)}>Publish Artifact Automation</Button>
    <Dialog open={confirm} onClose={() => { if (!mutation.busy) setConfirm(false) }} fullWidth maxWidth="sm"><DialogTitle>Publish this Artifact automation binding?</DialogTitle><DialogContent><Stack spacing={2}><Typography>Bind version {selected?.version.versionNumber} of {selected?.recipe.name} to this Artifact.</Typography><Alert severity="info">This publishes an immutable canonical Artifact Definition version. Existing evidence and assessment references remain pinned. No collection starts and no schedule is enabled by this action.</Alert></Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setConfirm(false)}>Cancel</Button><Button variant="contained" disabled={disabled || mutation.busy || !allowed || !selected} onClick={publish}>Confirm Publication</Button></DialogActions></Dialog>
  </Stack>
}