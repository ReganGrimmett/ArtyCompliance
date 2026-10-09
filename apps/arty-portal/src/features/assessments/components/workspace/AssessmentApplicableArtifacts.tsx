import AssessmentArtimationCollectAction from '../../../artimation/AssessmentArtimationCollectAction'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../../../auth/permissions'
import { readAssessmentEvidenceStatuses, type AssessmentCollectionEvidence } from '../../../../services/api/assessmentArtimationCollection'
import { authorizeEvidenceDownload } from '../../../../services/api/evidenceGovernance'
import { listOrganizationArtifacts, linkOrganizationArtifactToAssessment, type OrganizationArtifactLibraryItem } from '../../../../services/api/organizationArtifacts'
import { artimationSessionStamp } from '../../../artimation/artimationWorkspaceModel'
import { useArtimationRead } from '../../../artimation/useArtimationRead'
import { useAuthoringMutation } from '../../../artimation/useAuthoringMutation'
import { AuthoringReadState } from '../../../artimation/ArtimationAuthoringShared'
import { executeAuthorizedDownload, fetchAuthorizedEvidenceBlob } from '../../../evidence/evidenceDownload'

type Props = { organizationId: string; assessmentId: string; associatedIds: readonly string[]; evidenceRevision?: number; onAssociated: () => Promise<void> }
const evidenceRoute=(artifactId:string,versionId:string)=>`/artifacts/${encodeURIComponent(artifactId)}?tab=versions&versionId=${encodeURIComponent(versionId)}`
function errorMessage(caught:unknown){
 if(typeof caught==='object' && caught!==null && 'response' in caught){const response=(caught as {response?:{data?:{error?:string;detail?:string;title?:string}}}).response;return response?.data?.error??response?.data?.detail??response?.data?.title??'Evidence download could not be authorized.'}
 return caught instanceof Error?caught.message:'Evidence download could not be authorized.'
}
function evidenceStatus(evidence:AssessmentCollectionEvidence|null){
 if(!evidence)return {label:'Not collected for this Assessment',color:'default' as const}
 if(evidence.storageState==='Released'&&evidence.downloadAvailable)return {label:'Collected · Available',color:'success' as const}
 if(evidence.storageState==='Released')return {label:'Collected · Review required',color:'warning' as const}
 if(evidence.storageState==='Quarantined')return {label:'Collected · Security review',color:'warning' as const}
 return {label:`Collected · ${evidence.storageState}`,color:'default' as const}
}
export default function AssessmentApplicableArtifacts(props: Props) {
 const session = useArtySession(); const stamp = artimationSessionStamp(session)
 if (!stamp || session.context?.targetOrganizationId !== props.organizationId ||
     ![P.artifactView, P.assessmentView].every(p => session.context!.permissions.includes(p))) return null
 return <Inventory key={`${stamp}:${props.assessmentId}`} {...props}/>
}
function Inventory({ organizationId, assessmentId, associatedIds, evidenceRevision = 0, onAssociated }: Props) {
 const session = useArtySession(); const canLink = session.context!.permissions.includes(P.artifactUpload); const canDownload=session.context!.permissions.includes(P.artifactDownload)
 const [query,setQuery] = useState(''); const [page,setPage] = useState(1); const [method,setMethod] = useState(''); const [sort,setSort] = useState<'name' | 'lastUpdated'>('name')
 const [selected,setSelected] = useState<OrganizationArtifactLibraryItem | null>(null); const [downloading,setDownloading]=useState<string|null>(null)
 const [downloadNotice,setDownloadNotice]=useState<string|null>(null); const [downloadError,setDownloadError]=useState<string|null>(null); const [previewing,setPreviewing]=useState<string|null>(null)
 const [preview,setPreview]=useState<{artifactName:string;versionNumber:number;fileName:string;url:string}|null>(null); const previewOperation=useRef<AbortController|null>(null); const downloadOperation=useRef<AbortController|null>(null); const mutation = useAuthoringMutation()
 const loader = useCallback(async (target: string, signal: AbortSignal) => {
  const [inventory,collection]=await Promise.all([listOrganizationArtifacts(target, { applicableAssessmentId: assessmentId, search: query, collectionMethod: method,
   page, pageSize: 25, sortField: sort, sortDirection: sort === 'lastUpdated' ? 'desc' : 'asc' }, signal),readAssessmentEvidenceStatuses(target,assessmentId,signal)])
  if (!Array.isArray(inventory.items) || !Number.isInteger(inventory.totalCount) || inventory.totalCount < 0 ||
      inventory.items.some(item => item.ownerOrganizationId !== target || !item.artifactId || item.isArchived || item.isDeleted)) throw new Error('Unexpected Assessment Artifact scope.')
  return {inventory,collection}
 },[assessmentId,query,method,page,sort])
 const read = useArtimationRead(loader,true,JSON.stringify([assessmentId,query,method,page,sort,evidenceRevision]))
 const choices=useMemo(()=>new Map(read.data?.collection.items.map(item=>[item.artifactId,item])??[]),[read.data])
 useEffect(()=>()=>{previewOperation.current?.abort();downloadOperation.current?.abort()},[])
 useEffect(()=>()=>{if(preview)URL.revokeObjectURL(preview.url)},[preview])
 const associate = () => void mutation.run(async signal => {
  if (!canLink || !selected) return
  const receipt = await linkOrganizationArtifactToAssessment(organizationId, selected.artifactId, assessmentId,
   { artifactVersionId: selected.currentFinalizedVersionId ?? null, assessmentFrameworkNodeIds: [], linkReason: 'Linked from Assessment Artifacts / Evidence workspace.' }, signal)
  if (receipt.assessmentId !== assessmentId || receipt.artifactId !== selected.artifactId) throw new Error('Unexpected association receipt.')
  if (!signal.aborted) { setSelected(null); read.reload(); await onAssociated() }
 })
 const refreshAfterCollection=()=>{read.reload();void onAssociated()}
 const download=async(item:OrganizationArtifactLibraryItem,evidence:AssessmentCollectionEvidence)=>{
  if(!canDownload || !evidence.downloadAvailable || downloading)return
  const controller=new AbortController();downloadOperation.current=controller
  setDownloading(item.artifactId);setDownloadError(null);setDownloadNotice(null)
  try{const authorization=await authorizeEvidenceDownload(organizationId,assessmentId,item.artifactId,evidence.artifactVersionId,controller.signal)
   if(controller.signal.aborted)return
   await executeAuthorizedDownload(authorization,controller.signal);if(!controller.signal.aborted)setDownloadNotice(`${item.name} download started.`)}
  catch(caught){if(!controller.signal.aborted)setDownloadError(errorMessage(caught))}
  finally{if(downloadOperation.current===controller)downloadOperation.current=null;if(!controller.signal.aborted)setDownloading(null)}
 }
 const view=async(item:OrganizationArtifactLibraryItem,evidence:AssessmentCollectionEvidence)=>{
  if(!canDownload || !evidence.downloadAvailable || previewing)return
  previewOperation.current?.abort();const controller=new AbortController();previewOperation.current=controller
  setPreviewing(item.artifactId);setDownloadError(null)
  try{const authorization=await authorizeEvidenceDownload(organizationId,assessmentId,item.artifactId,evidence.artifactVersionId,controller.signal)
   if(!authorization.contentType.toLowerCase().startsWith('image/'))throw new Error('In-page viewing is available for image evidence. Download this file to review it.')
   const blob=await fetchAuthorizedEvidenceBlob(authorization,controller.signal);const url=URL.createObjectURL(blob)
   if(!controller.signal.aborted)setPreview({artifactName:item.name,versionNumber:evidence.versionNumber,fileName:authorization.fileName,url});else URL.revokeObjectURL(url)}
  catch(caught){if(!(caught instanceof DOMException&&caught.name==='AbortError'))setDownloadError(errorMessage(caught))}
  finally{if(previewOperation.current===controller)previewOperation.current=null;if(!controller.signal.aborted)setPreviewing(null)}
 }
 return <Stack spacing={2}>
  <Box sx={{display:'grid',gridTemplateColumns:{xs:'1fr',sm:'2fr 1fr'},gap:2}}>
   <Card variant="outlined"><CardContent><Typography variant="h6">Applicable Artifacts</Typography><Typography variant="h4" sx={{fontWeight:750}}>{read.data?.inventory.totalCount ?? (read.loading ? 'Loading' : 'Unavailable')}</Typography><Typography color="text.secondary">Current framework Objective mappings and governed Assessment applicability. Uncollected Artifacts are included.</Typography></CardContent></Card>
   <Card variant="outlined"><CardContent><Typography variant="h6">Assessment Associations</Typography><Typography variant="h4" sx={{fontWeight:750}}>{associatedIds.length}</Typography><Typography color="text.secondary">Canonical linked Artifacts. Evidence status below is specific to this Assessment.</Typography></CardContent></Card>
  </Box>
  <Card variant="outlined"><CardContent><Stack spacing={2}>
   <Stack direction={{xs:'column',md:'row'}} spacing={1.5}>
    <TextField label="Search applicable Artifacts" value={query} onChange={e=>{setQuery(e.target.value);setPage(1)}} fullWidth/>
    <TextField select label="Collection method" value={method} onChange={e=>{setMethod(e.target.value);setPage(1)}} sx={{minWidth:190}}><MenuItem value="">All methods</MenuItem><MenuItem value="Automatic">Automatic</MenuItem><MenuItem value="Manual">Manual</MenuItem></TextField>
    <TextField select label="Sort applicable Artifacts" value={sort} onChange={e=>{setSort(e.target.value === 'lastUpdated' ? 'lastUpdated' : 'name');setPage(1)}} sx={{minWidth:190}}><MenuItem value="name">Name</MenuItem><MenuItem value="lastUpdated">Recently updated</MenuItem></TextField>
   </Stack>
   <AuthoringReadState {...read}/>
   {downloadNotice&&<Alert severity="success" onClose={()=>setDownloadNotice(null)}>{downloadNotice}</Alert>}{downloadError&&<Alert severity="warning" onClose={()=>setDownloadError(null)}>{downloadError}</Alert>}
   {read.data && !read.data.inventory.items.length && <Alert severity="info">No active Artifacts match the current Assessment framework mappings and applicability. Review the Artifact mappings and Assessment scope.</Alert>}
   {read.data && read.data.inventory.items.length > 0 && <TableContainer tabIndex={0} role="region" aria-label="Applicable Assessment Artifacts" sx={{overflowX:'auto','& .MuiButton-text.MuiButton-colorPrimary':{color:'primary.dark'}}}><Table size="small" sx={{minWidth:1120}}>
    <TableHead><TableRow><TableCell>Artifact</TableCell><TableCell>Type / collection</TableCell><TableCell>Artifact mappings</TableCell><TableCell>Assessment state</TableCell><TableCell>Evidence for this Assessment</TableCell><TableCell>Collected</TableCell><TableCell>Actions</TableCell></TableRow></TableHead>
    <TableBody>{read.data.inventory.items.map(item=>{const choice=choices.get(item.artifactId);const evidence=choice?.latestEvidence??null;const status=evidenceStatus(evidence);const route=evidence?evidenceRoute(item.artifactId,evidence.artifactVersionId):null;return <TableRow key={item.artifactId}>
     <TableCell><Button component={Link} to={`/artifacts/${encodeURIComponent(item.artifactId)}`} sx={{textAlign:'left',justifyContent:'flex-start',fontWeight:700}}>{item.name}</Button></TableCell>
     <TableCell>{item.artifactType}<Typography variant="body2" color="text.secondary">{item.collectionMethod}</Typography></TableCell>
     <TableCell>{item.objectiveMappingCount ?? 0}</TableCell>
     <TableCell><Chip size="small" variant="outlined" label={associatedIds.includes(item.artifactId) ? 'Associated' : 'Not associated'}/></TableCell>
     <TableCell><Chip size="small" color={status.color} variant={evidence?'filled':'outlined'} label={status.label}/>{evidence&&<><Typography variant="body2" color="text.secondary">Version {evidence.versionNumber} · {evidence.fileName}</Typography>{evidence.downloadUnavailableReason&&<Typography variant="body2" color="warning.main">{evidence.downloadUnavailableReason}</Typography>}</>}</TableCell>
     <TableCell>{evidence?new Date(evidence.collectedAtUtc).toLocaleString():'—'}</TableCell>
     <TableCell><Stack direction="row" useFlexGap sx={{flexWrap:'wrap',gap:.5}}>
      {item.collectionMethod === 'Automatic' && <AssessmentArtimationCollectAction assessmentId={assessmentId} organizationId={organizationId} artifactId={item.artifactId} onSettled={refreshAfterCollection}/>}
      {canLink && !associatedIds.includes(item.artifactId) && <Button onClick={()=>setSelected(item)} disabled={mutation.busy} aria-label={`Associate ${item.name}`}>Associate</Button>}
      {evidence&&canDownload&&evidence.contentType.toLowerCase().startsWith('image/')&&<Button disabled={!evidence.downloadAvailable||Boolean(previewing)} title={evidence.downloadUnavailableReason??undefined} onClick={()=>void view(item,evidence)}>{previewing===item.artifactId?'Preparing view':'View'}</Button>}
      {route&&<Button component={Link} to={route}>Evidence history</Button>}
      {route&&<Button component={Link} to={route} target="_blank" rel="noopener noreferrer">Open history in new tab</Button>}
      {evidence&&canDownload&&<Button disabled={!evidence.downloadAvailable||Boolean(downloading)} title={evidence.downloadUnavailableReason??undefined} onClick={()=>void download(item,evidence)}>{downloading===item.artifactId?'Preparing download':evidence.downloadAvailable?(evidence.contentType.toLowerCase()==='image/png'?'Download PNG':'Download'):'Download unavailable'}</Button>}
      {session.context!.permissions.includes(P.artimationAutomationView) && <Button component={Link} to={`/artifacts/${encodeURIComponent(item.artifactId)}?tab=automation`}>Automation</Button>}
     </Stack></TableCell>
    </TableRow>})}</TableBody>
   </Table></TableContainer>}
   <Stack direction="row" spacing={1} sx={{alignItems:'center',flexWrap:'wrap'}}><Button disabled={page===1 || read.loading} onClick={()=>setPage(p=>p-1)}>Previous applicable Artifacts</Button><Typography>Page {page}</Typography><Button disabled={!read.data || page*25>=read.data.inventory.totalCount || read.loading} onClick={()=>setPage(p=>p+1)}>Next applicable Artifacts</Button><Button onClick={read.reload}>Refresh evidence status</Button></Stack>
   {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
  </Stack></CardContent></Card>
  <Dialog open={Boolean(preview)} onClose={()=>setPreview(null)} fullWidth maxWidth="lg" aria-labelledby="assessment-evidence-preview-title"><DialogTitle id="assessment-evidence-preview-title">{preview?.artifactName} · Evidence version {preview?.versionNumber}</DialogTitle><DialogContent dividers><Stack spacing={1}><Typography color="text.secondary">{preview?.fileName}</Typography>{preview&&<Box component="img" src={preview.url} alt={`${preview.artifactName} evidence version ${preview.versionNumber}`} sx={{display:'block',width:'100%',height:'auto',maxHeight:'75vh',objectFit:'contain',bgcolor:'grey.100'}}/>}</Stack></DialogContent><DialogActions>{preview&&<Button component="a" href={preview.url} target="_blank" rel="noopener noreferrer">Open image in new tab</Button>}<Button onClick={()=>setPreview(null)}>Close view</Button></DialogActions></Dialog>
  <Dialog open={Boolean(selected)} onClose={()=>{if(!mutation.busy)setSelected(null)}} fullWidth maxWidth="sm"><DialogTitle>Associate Artifact with this Assessment?</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}><Typography>{selected?.name}</Typography><Typography>ARTY resolves the mapped Objectives using the current Assessment framework and validated semantic version relationships.</Typography><Alert severity="info">This creates canonical associations. It does not collect evidence, change Assessment determinations, overwrite historical versions or create a duplicate Artifact.</Alert></Stack></DialogContent><DialogActions><Button onClick={()=>setSelected(null)} disabled={mutation.busy}>Cancel</Button><Button variant="contained" onClick={associate} disabled={mutation.busy || !canLink}>Associate Artifact</Button></DialogActions></Dialog>
 </Stack>
}