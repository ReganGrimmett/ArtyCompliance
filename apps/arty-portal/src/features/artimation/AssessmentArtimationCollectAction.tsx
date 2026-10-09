import ArtimationCollectionWatch from './ArtimationCollectionWatch'
import { useCallback, useState } from 'react'
import { Alert, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { collectAssessmentArtifacts, readAssessmentCollection, type CollectionRequest, type CollectionResult } from '../../services/api/assessmentArtimationCollection'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function AssessmentArtimationCollectAction({ assessmentId, organizationId, artifactId, onAdmitted, onSettled }: { assessmentId: string; organizationId: string; artifactId?: string; onAdmitted?: () => void; onSettled?: () => void }) {
 const session = useArtySession(); const stamp = artimationSessionStamp(session)
 if (!stamp || session.context?.targetOrganizationId !== organizationId || !canCollectArtimation(session.context.permissions) || !session.context.permissions.includes(P.assessmentView)) return null
 return <Collect key={`${stamp}:${assessmentId}:${artifactId ?? ''}`} assessmentId={assessmentId} artifactId={artifactId} onAdmitted={onAdmitted} onSettled={onSettled}/>
}
function Collect({ assessmentId, artifactId, onAdmitted, onSettled }: { assessmentId: string; artifactId?: string; onAdmitted?: () => void; onSettled?: () => void }) {
 const session = useArtySession(); const target = session.context!.targetOrganizationId
 const bulk = session.context!.permissions.includes(P.artimationBulkCollect)
 const [open,setOpen] = useState(false); const [selection,setSelection] = useState<string[]>(artifactId ? [artifactId] : [])
 const [pending,setPending] = useState<CollectionRequest | null>(null); const [receipt,setReceipt] = useState<CollectionResult | null>(null)
 const [watchAfter,setWatchAfter]=useState(false); const [completed,setCompleted]=useState<Record<string,string>>({}); const [watchArtifact,setWatchArtifact]=useState<string|null>(null)
 const mutation = useAuthoringMutation()
 const loader = useCallback((owner: string, signal: AbortSignal) => readAssessmentCollection(owner, assessmentId, signal),[assessmentId])
 const read = useArtimationRead(loader,open,assessmentId)
 const selected = selection.filter(id=>read.data?.items.some(x=>x.artifactId===id && x.available))
 const submit = () => void mutation.run(async signal=>{
  const request = pending ?? { artifactIds: selected, idempotencyKey: crypto.randomUUID() }
  if (!request.artifactIds.length || request.artifactIds.length > 100 || request.artifactIds.length > 1 && !bulk) return
  setPending(request)
  const result = await collectAssessmentArtifacts(target,assessmentId,request,signal)
  if (!signal.aborted) { setReceipt(result); setCompleted({}); setPending(null); setWatchArtifact(watchAfter ? result.items.find(x=>x.admission)?.artifactId ?? null : null); onAdmitted?.() }
 })
 return <><Button variant="outlined" onClick={()=>{if(!pending){setReceipt(null);setWatchArtifact(null);setSelection(artifactId?[artifactId]:[])}setOpen(true)}}>{artifactId ? 'Collect with Artimation' : 'Collect Now'}</Button>
  <Dialog open={open} onClose={()=>{if(!mutation.busy)setOpen(false)}} fullWidth maxWidth="md"><DialogTitle>Collect Assessment Artifacts</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}>
   <Typography>Select the Artifacts to collect for this Assessment. ARTY uses their saved automation settings.</Typography>
   <AuthoringReadState {...read}/>
   {read.data?.items.length===0 && <Alert severity="info">No Artifacts match this Assessment's current scope and framework mappings.</Alert>}
   {read.data && !receipt && <>
    {bulk && <Button disabled={mutation.busy || Boolean(pending)} onClick={()=>setSelection(read.data!.items.filter(x=>x.available).map(x=>x.artifactId))}>Select all available Artifacts</Button>}
    {read.data.items.map(item=><Stack key={item.artifactId} spacing={.5} sx={{borderBottom:1,borderColor:'divider',pb:1}}>
     <FormControlLabel control={<Checkbox checked={selected.includes(item.artifactId)} disabled={!item.available || mutation.busy || Boolean(pending)} onChange={(_,checked)=>setSelection(previous=>checked ? bulk ? [...previous.filter(id=>id!==item.artifactId),item.artifactId] : [item.artifactId] : previous.filter(id=>id!==item.artifactId))}/>} label={item.name}/>
     {!item.available && <Typography variant="body2" color="text.secondary">{item.collectionMethod==='Automatic' ? 'Collection is not ready yet. Complete the saved Automation configuration.' : item.unavailableReason}</Typography>}
     {!item.available && session.context!.permissions.includes(P.artimationAutomationView) && item.collectionMethod==='Automatic' && <Button component={Link} to={`/artifacts/${encodeURIComponent(item.artifactId)}?tab=automation`}>Configure {item.name}</Button>}
    </Stack>)}
    <Typography>{selected.length} Artifact(s) selected. Collection begins only after confirmation.</Typography>
    {selected.length > 1 && <Alert severity="info">ARTY groups Artifacts that use the same Authentication Source. Complete Microsoft sign-in once, then ARTY continues the compatible collections in order.</Alert>}
   </>}
   {!receipt && session.context!.permissions.includes(P.artimationRunsView) && <FormControlLabel control={<Checkbox checked={watchAfter} disabled={mutation.busy} onChange={(_,checked)=>setWatchAfter(checked)}/>} label="Watch collection after starting"/>}
   {pending && !mutation.busy && <Alert severity="warning">The request outcome is unverified. Retry this exact selection to recover its durable receipts.</Alert>}
   {mutation.message && <Alert severity="warning">Collection could not be verified. The original selection is retained.</Alert>}
   {receipt?.authenticationReuseEnabled && <Alert severity="success">One Microsoft sign-in is shared securely for this collection. ARTY will continue each compatible Artifact in order and close the browser session when the group finishes.</Alert>}
   {receipt && receipt.items.map(item=><Alert key={item.artifactId} severity={item.admission ? 'info' : 'warning'}>
    {read.data?.items.find(x=>x.artifactId===item.artifactId)?.name ?? 'Selected Artifact'}: {item.admission ? `${completed[item.artifactId] ?? `Initial admission state: ${item.admission.job.state}`}` : 'Not queued. Review the Artifact configuration and try again.'}
    {item.admission && session.context!.permissions.includes(P.artimationRunsView) && <Button color="inherit" onClick={()=>setWatchArtifact(item.artifactId)}>Watch {read.data?.items.find(x=>x.artifactId===item.artifactId)?.name ?? 'collection'}</Button>}
    {item.admission && session.context!.permissions.includes(P.artimationRunsView) && <Button component={Link} color="inherit" to={`${artimationRoot}/runs/${item.admission.job.id}`}>View live run</Button>}
   </Alert>)}
   {watchArtifact && receipt?.items.find(x=>x.artifactId===watchArtifact)?.admission && <>
    <Button sx={{alignSelf:'flex-start'}} onClick={()=>setWatchArtifact(null)}>Hide progress</Button>
    <ArtimationCollectionWatch runId={receipt.items.find(x=>x.artifactId===watchArtifact)!.admission!.job.id} artifactId={watchArtifact} assessmentId={assessmentId} organizationId={target} onSettled={state=>{setCompleted(previous=>({...previous,[watchArtifact]:state}));onSettled?.();const next=receipt.items.find(item=>item.admission && item.artifactId!==watchArtifact && !completed[item.artifactId]);if(next)setWatchArtifact(next.artifactId)}}/>
   </>}
  </Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={()=>setOpen(false)}>Close</Button>
   {!receipt && <Button variant="contained" disabled={mutation.busy || !pending && (selected.length===0 || selected.length>100 || selected.length>1 && !bulk)} onClick={submit}>{pending ? 'Retry original collection' : 'Confirm collection'}</Button>}
  </DialogActions></Dialog></>
}