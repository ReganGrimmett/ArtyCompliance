import { useCallback, useEffect, useRef } from 'react'
import { Alert, Button, Card, CardContent, Chip, LinearProgress, Stack, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readRun, readRunEvidence, readRunOperationalState, type ArtimationRun, type RunEvidence, type RunOperationalState } from '../../services/api/artimationRuns'
import { artimationRoot, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
type Snapshot={run:ArtimationRun;observations:RunOperationalState;evidence:RunEvidence|null;evidenceVisible:boolean}
const terminal=(state:string)=>['Succeeded','Failed','Cancelled','TimedOut'].includes(state)
const refresh=(snapshot:Snapshot)=>!terminal(snapshot.run.state) || snapshot.run.state==='Succeeded' && snapshot.evidenceVisible &&
 (!snapshot.evidence || snapshot.evidence.completedOutputCount<snapshot.evidence.outputCount ||
  !snapshot.observations.summary.evidenceState || ['Preparing','Uploading'].includes(snapshot.observations.summary.evidenceState))
export default function ArtimationCollectionWatch({runId,artifactId,assessmentId=null,organizationId,onSettled}:{runId:string;artifactId:string;assessmentId?:string|null;organizationId:string;onSettled?:(state:string)=>void}) {
 const session=useArtySession();const stamp=artimationSessionStamp(session)
 if(!stamp || session.context?.targetOrganizationId!==organizationId || !session.context.permissions.includes(P.artimationRunsView))return null
 return <Watch key={`${stamp}:${runId}:${artifactId}:${assessmentId}`} runId={runId} artifactId={artifactId} assessmentId={assessmentId} onSettled={onSettled}/>
}
function Watch({runId,artifactId,assessmentId,onSettled}:{runId:string;artifactId:string;assessmentId:string|null;onSettled?:(state:string)=>void}) {
 const session=useArtySession();const evidenceVisible=session.context!.permissions.includes(P.artimationEvidenceView)
 const loader=useCallback(async(target:string,signal:AbortSignal):Promise<Snapshot>=>{
  const [run,observations]=await Promise.all([readRun(target,runId,signal),readRunOperationalState(target,runId,signal)])
  if(run.originArtifactId!==artifactId || run.assessmentId!==assessmentId || observations.summary.originArtifactId!==artifactId)throw new Error('Unexpected collection progress scope.')
  const evidence=evidenceVisible && run.state==='Succeeded' ? await readRunEvidence(target,runId,signal,{assessmentId,originArtifactId:artifactId}) : null
  return {run,observations,evidence,evidenceVisible}
 },[runId,artifactId,assessmentId,evidenceVisible])
 const read=useArtimationRead(loader,true,runId,{intervalMs:5000,while:refresh});const data=read.data
 const notified=useRef(false)
 useEffect(()=>{if(data && !refresh(data) && !notified.current){notified.current=true;onSettled?.(data.run.state)}},[data,onSettled])
 return <Card variant="outlined" component="section" aria-label="Collection progress"><CardContent><Stack spacing={1.5}>
  <Stack direction="row" useFlexGap sx={{justifyContent:'space-between',alignItems:'center',flexWrap:'wrap',gap:1}}><Typography variant="h6">Collection progress</Typography><Button sx={{color:'primary.dark'}} onClick={read.reload}>Refresh collection progress</Button></Stack>
  <AuthoringReadState {...read}/>
  {data && <>
   <Typography sx={{fontWeight:700}}>{data.observations.summary.artifactName ?? 'Selected Artifact'}</Typography>
   <Chip sx={{alignSelf:'flex-start'}} label={data.run.state}/>
   {read.error ? <Alert severity="warning">Live updates are unavailable. Showing the last verified status.</Alert> : <Typography variant="body2" role="status">{refresh(data)?'Status updates automatically every 5 seconds.':'Collection execution has settled.'}{read.updatedAt && ` Last verified: ${new Date(read.updatedAt).toLocaleTimeString()}`}</Typography>}
   {!terminal(data.run.state) && !read.error && <LinearProgress aria-label="Collection is active"/>}
   <Typography>{data.run.state==='Queued'?'Waiting for an available runner.':data.run.state==='ReviewPending'?'Waiting for authorized review.':`${data.observations.summary.settledNodeCount} recorded steps settled · ${data.observations.summary.runningNodeCount} running`}</Typography>
   {data.observations.nodes.items.some(node=>node.state==='Running' && node.microsoftAuthenticationActive) && <Alert severity="info">Microsoft sign-in checkpoint is active. If prompted, complete sign-in in the Browser runner window. Collection resumes automatically after the authorized directory is verified.</Alert>}
   {data.run.cancellationRequested && <Alert severity="info">Cancellation requested.</Alert>}
   {data.run.state==='Succeeded' && <Alert severity="info">Execution succeeded. {data.evidenceVisible ? data.evidence ? `${data.evidence.completedOutputCount} of ${data.evidence.outputCount} evidence outputs materialized · ${data.observations.summary.evidenceState ?? data.evidence.state}` : 'Evidence materialization is not yet confirmed.' : 'Evidence status requires evidence viewing permission.'}</Alert>}
   {['Failed','TimedOut'].includes(data.run.state) && <Alert severity="warning">Collection needs attention. Open run details to review the result and authorized retry options.</Alert>}
   <Button component={Link} to={`${artimationRoot}/runs/${encodeURIComponent(runId)}`} sx={{alignSelf:'flex-start',color:'primary.dark'}}>Open run details</Button>
  </>}
 </Stack></CardContent></Card>
}