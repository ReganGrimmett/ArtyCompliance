import { useCallback, useState } from 'react'
import { Alert, Button, Checkbox, FormControlLabel, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import type { RunAdmission } from '../../services/api/artimationRuns'
import { collectConfiguredArtifact, readArtifactCollection } from '../../services/api/assessmentArtimationCollection'
import { artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationCollectionWatch from './ArtimationCollectionWatch'
type PendingCollection = { idempotencyKey: string; assessmentId: string | null }
export default function ArtifactArtimationCollectAction({ artifactId, expectedTargetOrganizationId, label = 'Run Now', disabled = false, onAdmitted, onSettled }: {
 artifactId: string; expectedTargetOrganizationId: string; label?: string; disabled?: boolean; onAdmitted?: () => void; onSettled?: () => void;
}) {
 const session=useArtySession(); const stamp=artimationSessionStamp(session)
 if(!stamp || session.context?.targetOrganizationId!==expectedTargetOrganizationId || !canCollectArtimation(session.context.permissions) ||
   !session.context.permissions.includes(P.artifactView) || !session.context.permissions.includes(P.artimationAutomationView))return null
 return <Collect key={`${stamp}:${artifactId}`} artifactId={artifactId} label={label} disabled={disabled} onAdmitted={onAdmitted} onSettled={onSettled}/>
}
function Collect({artifactId,label,disabled,onAdmitted,onSettled}:{artifactId:string;label:string;disabled:boolean;onAdmitted?:()=>void;onSettled?:()=>void}) {
 const session=useArtySession(); const target=session.context!.targetOrganizationId
 const [open,setOpen]=useState(false); const [pending,setPending]=useState<PendingCollection|null>(null); const [receipt,setReceipt]=useState<RunAdmission|null>(null)
 const [assessmentId,setAssessmentId]=useState(''); const [showRun,setShowRun]=useState(false); const [watchAfter,setWatchAfter]=useState(false); const mutation=useAuthoringMutation()
 const loader=useCallback((owner:string,signal:AbortSignal)=>readArtifactCollection(owner,artifactId,signal),[artifactId])
 const read=useArtimationRead(loader,open,artifactId)
 const selectedAssessment=read.data?.assessments.length===1 ? read.data.assessments[0] : read.data?.assessments.find(item=>item.assessmentId===assessmentId)
 const assessmentRequired=Boolean(read.data?.assessments.length)
 const ready=Boolean(read.data?.item.available && (!assessmentRequired || selectedAssessment?.available))
 const submit=()=>void mutation.run(async signal=>{
  if(!pending && !ready)return
  const request=pending ?? {idempotencyKey:crypto.randomUUID(),assessmentId:selectedAssessment?.assessmentId ?? null};setPending(request)
  const result=await collectConfiguredArtifact(target,artifactId,request.idempotencyKey,request.assessmentId,signal)
  if(!signal.aborted){setReceipt(result);setShowRun(watchAfter);setPending(null);onAdmitted?.()}
 })
 return <><Button variant="outlined" disabled={disabled} onClick={()=>{if(!pending){setReceipt(null);setShowRun(false);setAssessmentId('');read.reload()}setOpen(true)}}>{label}</Button>
  <Dialog open={open} onClose={()=>{if(!mutation.busy)setOpen(false)}} fullWidth maxWidth="md"><DialogTitle>Collect Artifact</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}>
   <Typography>Review the Artifact and where its evidence should be recorded. ARTY uses the saved automation settings.</Typography>
   <AuthoringReadState {...read}/>
   {read.data && <Typography variant="h6">{read.data.item.name}</Typography>}
   {read.data && !read.data.item.available && !receipt && <Alert severity="warning">{read.data.item.unavailableReason ?? 'Collection is not ready yet. Finish this Artifact’s Automation configuration before collecting.'}<Button color="inherit" component={Link} to={`/artifacts/${encodeURIComponent(artifactId)}?tab=automation`}>Configure Automation</Button></Alert>}
   {read.data && !receipt && read.data.assessments.length===0 && <Alert severity="info">No active Assessment currently matches this Artifact. This collection will be recorded as organization evidence.</Alert>}
   {read.data && !receipt && read.data.assessments.length===1 && <Alert severity={read.data.assessments[0].available?'info':'warning'}>This collection will be recorded for <strong>{read.data.assessments[0].name}</strong>. {!read.data.assessments[0].available && read.data.assessments[0].unavailableReason}</Alert>}
   {read.data && !receipt && read.data.assessments.length>1 && <TextField select required fullWidth label="Collect for Assessment" value={assessmentId} disabled={mutation.busy || Boolean(pending)} onChange={event=>setAssessmentId(event.target.value)} helperText="Choose the Assessment that should receive and track this evidence.">
    <MenuItem value="" disabled>Select an Assessment</MenuItem>{read.data.assessments.map(item=><MenuItem key={item.assessmentId} value={item.assessmentId} disabled={!item.available}>{item.name} · {item.status}{item.available?'':' · Collection setup needs attention'}</MenuItem>)}
   </TextField>}
   {!receipt && <Typography>Collection starts only after confirmation. The selected Assessment will track the resulting evidence and its mapped Objectives.</Typography>}
   {!receipt && session.context!.permissions.includes(P.artimationRunsView) && <FormControlLabel control={<Checkbox checked={watchAfter} disabled={mutation.busy} onChange={(_,checked)=>setWatchAfter(checked)}/>} label="Watch collection after starting"/>}
   {pending && !mutation.busy && <Alert severity="warning">The outcome is unverified. Retry the original collection to recover its durable receipt.</Alert>}
   {mutation.message && <Alert severity="warning">{mutation.message} The original request is retained.</Alert>}
   {receipt && <Alert severity="info">Initial admission state: {receipt.job.state}. {receipt.job.assessmentId ? 'Evidence will be recorded for the selected Assessment after collection completes.' : 'This is an organization evidence collection.'}
    {session.context!.permissions.includes(P.artimationRunsView) && <Button color="inherit" onClick={()=>setShowRun(value=>!value)}>{showRun ? 'Hide progress' : 'Watch collection'}</Button>}
   </Alert>}
   {receipt && showRun && <ArtimationCollectionWatch runId={receipt.job.id} artifactId={artifactId} assessmentId={receipt.job.assessmentId} organizationId={target} onSettled={onSettled}/>}
  </Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={()=>setOpen(false)}>Close</Button>
   {!receipt && <Button variant="contained" disabled={mutation.busy || !pending && !ready} onClick={submit}>{pending ? 'Retry original collection' : 'Confirm collection'}</Button>}
  </DialogActions></Dialog></>
}