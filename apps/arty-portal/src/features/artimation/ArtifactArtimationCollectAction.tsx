import { useCallback, useState } from 'react'
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import type { RunAdmission } from '../../services/api/artimationRuns'
import { collectConfiguredArtifact, readArtifactCollection } from '../../services/api/assessmentArtimationCollection'
import { artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { ArtimationArtifactRunDetail } from './ArtimationRunsPage'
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
 const [showRun,setShowRun]=useState(false); const [visibleRun,setVisibleRun]=useState<string|null>(null); const mutation=useAuthoringMutation()
 const loader=useCallback((owner:string,signal:AbortSignal)=>readArtifactCollection(owner,artifactId,signal),[artifactId])
 const read=useArtimationRead(loader,open,artifactId)
 const submit=()=>void mutation.run(async signal=>{
  if(!pending && !read.data?.available)return
  const key=pending ?? crypto.randomUUID();setPending(key)
  const result=await collectConfiguredArtifact(target,artifactId,key,signal)
  if(!signal.aborted){setReceipt(result);setVisibleRun(result.job.id);setPending(null);onAdmitted?.()}
 })
 return <><Button variant="outlined" disabled={disabled} onClick={()=>setOpen(true)}>{label}</Button>
  <Dialog open={open} onClose={()=>{if(!mutation.busy)setOpen(false)}} fullWidth maxWidth="md"><DialogTitle>Collect Artifact</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}>
   <Typography>ARTY uses this Artifact's saved published automation, governed Connection and managed collection settings.</Typography>
   <AuthoringReadState {...read}/>
   {read.data && <Typography variant="h6">{read.data.name}</Typography>}
   {read.data && !read.data.available && !receipt && <Alert severity="warning">{read.data.unavailableReason}<Button color="inherit" component={Link} to={`/artifacts/${encodeURIComponent(artifactId)}?tab=automation`}>Configure Automation</Button></Alert>}
   {!receipt && <Typography>Collection starts only after confirmation. Assessment collection and Objective propagation use the Assessment's Collect Now action.</Typography>}
   {pending && !mutation.busy && <Alert severity="warning">The outcome is unverified. Retry the original collection to recover its durable receipt.</Alert>}
   {mutation.message && <Alert severity="warning">Collection could not be verified. The original request is retained.</Alert>}
   {receipt && <Alert severity="info">Persisted run state: {receipt.job.state}. Evidence acceptance is verified separately.
    {session.context!.permissions.includes(P.artimationRunsView) && <Button color="inherit" onClick={()=>setShowRun(true)}>View Artifact run</Button>}
   </Alert>}
   {receipt && showRun && <ArtimationArtifactRunDetail runId={visibleRun ?? receipt.job.id} artifactId={artifactId} onContinuation={id=>{setVisibleRun(id);onAdmitted?.()}}/>}
  </Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={()=>setOpen(false)}>Close</Button>
   {!receipt && <Button variant="contained" disabled={mutation.busy || !pending && !read.data?.available} onClick={submit}>{pending ? 'Retry original collection' : 'Confirm collection'}</Button>}
  </DialogActions></Dialog></>
}