import { useState } from 'react'
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { publishArtifactAutomationBinding, type ArtifactAutomationPublicationReceipt } from '../../services/api/artifactAutomationExperience'
import { canAuthorArtimation } from './artimationWorkspaceModel'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtifactAutomationPublication({ artifactId, artifactToken, configurationToken, recipeId, boundVersionId,
  disabled, onPublished }: { artifactId: string; artifactToken: string; configurationToken: string | null; recipeId: string;
  boundVersionId: string | null; disabled: boolean; onPublished: (receipt: ArtifactAutomationPublicationReceipt) => void }) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId
  const [confirm, setConfirm] = useState(false); const mutation = useAuthoringMutation()
  const allowed = canAuthorArtimation(session.context, P.artimationAutomationPublish) &&
    [P.artifactUpload, P.frameworkManage, P.frameworkPublish].every(permission => session.context!.permissions.includes(permission))
  const publish = () => void mutation.run(async signal => {
    if (!allowed || disabled || !configurationToken) return
    const receipt = await publishArtifactAutomationBinding(target, artifactId, artifactToken, configurationToken, recipeId, signal)
    if (!signal.aborted) { setConfirm(false); onPublished(receipt) }
  })
  return <Stack spacing={1.5}>
    <Typography variant="subtitle2" sx={{ fontWeight: 750 }}>Artifact Automation</Typography>
    <Typography variant="body2" color="text.secondary">Activate the saved automation for this Artifact. ARTY selects and pins this Artifact automation’s current immutable version automatically.</Typography>
    {!allowed && <Alert severity="info">Artifact upload, Automation publish and framework manage/publish permissions are required in the direct owner workspace.</Alert>}
    {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
    {boundVersionId && <Alert severity="success">This Artifact already has an activated automation. Activating again safely pins its latest published version.</Alert>}
    <Button variant="contained" disabled={disabled || mutation.busy || !allowed || !configurationToken} onClick={() => setConfirm(true)}>Activate Automation</Button>
    <Dialog open={confirm} onClose={() => { if (!mutation.busy) setConfirm(false) }} fullWidth maxWidth="sm"><DialogTitle>Activate this Artifact automation?</DialogTitle><DialogContent><Stack spacing={2}><Typography>ARTY will use the published automation that belongs to this Artifact and pin its exact immutable version automatically.</Typography><Alert severity="info">Activation makes the automation available for governed collection. Existing evidence and assessment references remain pinned. No collection starts and no schedule is enabled by this action.</Alert></Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setConfirm(false)}>Cancel</Button><Button variant="contained" disabled={disabled || mutation.busy || !allowed || !configurationToken} onClick={publish}>Confirm Activation</Button></DialogActions></Dialog>
  </Stack>
}