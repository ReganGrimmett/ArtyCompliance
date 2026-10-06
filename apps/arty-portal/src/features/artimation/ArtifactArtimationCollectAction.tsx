import { useCallback, useState } from 'react'
import { Alert, Button, Checkbox, FormControlLabel, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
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
export default function ArtifactArtimationCollectAction({ artifactId, expectedTargetOrganizationId, label = 'Run Now', disabled = false, onAdmitted }: {
 artifactId: string; expectedTargetOrganizationId: string; label?: string; disabled?: boolean; onAdmitted?: () => void;
}) {
 const session=useArtySession(); const stamp=artimationSessionStamp(session)
 if(!stamp || session.context?.targetOrganizationId!==expectedTargetOrganizationId || !canCollectArtimation(session.context.permissions) ||
   !session.context.permissions.includes(P.artifactView) || !session.context.permissions.includes(P.artimationAutomationView))return null
 return <Collect key={`${stamp}:${artifactId}`} artifactId={artifactId} label={label} disabled={disabled} onAdmitted={onAdmitted}/>
}
function Collect({artifactId,label,disabled,onAdmitted}:{artifactId:string;label:string;disabled:boolean;onAdmitted?:()=>void}) {
 const session=useArtySession(); const target=session.context!.targetOrganizationId
 const [open,setOpen]=useState(false); const [pending,setPending]=useState<string|null>(null); const [receipt,setReceipt]=useState<RunAdmission|null>(null)
 const [showRun,setShowRun]=useState(false); const [watchAfter,setWatchAfter]=useState(false); const mutation=useAuthoringMutation()
 const loader=useCallback((owner:string,signal:AbortSignal)=>readArtifactCollection(owner,artifactId,signal),[artifactId])
 const read=useArtimationRead(loader,open,artifactId)
 const submit=()=>void mutation.run(async signal=>{
  if(!pending && !read.data?.available)return
  const key=pending ?? crypto.randomUUID();setPending(key)
  const result=await collectConfiguredArtifact(target,artifactId,key,signal)
  if(!signal.aborted){setReceipt(result);setShowRun(watchAfter);setPending(null);onAdmitted?.()}
 })
 return <><Button variant="outlined" disabled={disabled} onClick={()=>{if(!pending){setReceipt(null);setShowRun(false)}setOpen(true)}}>{label}</Button>
  <Dialog open={open} onClose={()=>{if(!mutation.busy)setOpen(false)}} fullWidth maxWidth="md"><DialogTitle>Collect Artifact</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}>
   <Typography>Review the Artifact below. ARTY will collect it using its saved automation settings.</Typography>
   <AuthoringReadState {...read}/>
   {read.data && <Typography variant="h6">{read.data.name}</Typography>}
   {read.data && !read.data.available && !receipt && <Alert severity="warning">{read.data.unavailableReason ?? 'Collection is not ready yet. Finish this Artifact’s Automation configuration before collecting.'}<Button color="inherit" component={Link} to={`/artifacts/${encodeURIComponent(artifactId)}?tab=automation`}>Configure Automation</Button></Alert>}
   {!receipt && <Typography>Collection starts only after confirmation. Assessment collection and Objective propagation use the Assessment's Collect Now action.</Typography>}
   {!receipt && session.context!.permissions.includes(P.artimationRunsView) && <FormControlLabel control={<Checkbox checked={watchAfter} disabled={mutation.busy} onChange={(_,checked)=>setWatchAfter(checked)}/>} label="Watch collection after starting"/>}
   {pending && !mutation.busy && <Alert severity="warning">The outcome is unverified. Retry the original collection to recover its durable receipt.</Alert>}
   {mutation.message && <Alert severity="warning">{mutation.message} The original request is retained.</Alert>}
   {receipt && <Alert severity="info">Initial admission state: {receipt.job.state}. Evidence acceptance is verified separately.
    {session.context!.permissions.includes(P.artimationRunsView) && <Button color="inherit" onClick={()=>setShowRun(value=>!value)}>{showRun ? 'Hide progress' : 'Watch collection'}</Button>}
   </Alert>}
   {receipt && showRun && <ArtimationCollectionWatch runId={receipt.job.id} artifactId={artifactId} organizationId={target}/>}
  </Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={()=>setOpen(false)}>Close</Button>
   {!receipt && <Button variant="contained" disabled={mutation.busy || !pending && !read.data?.available} onClick={submit}>{pending ? 'Retry original collection' : 'Confirm collection'}</Button>}
  </DialogActions></Dialog></>
}