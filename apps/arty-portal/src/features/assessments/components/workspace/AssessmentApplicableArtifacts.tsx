import AssessmentArtimationCollectAction from '../../../artimation/AssessmentArtimationCollectAction'
import { useCallback, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../../../auth/permissions'
import { listOrganizationArtifacts, linkOrganizationArtifactToAssessment, type OrganizationArtifactLibraryItem } from '../../../../services/api/organizationArtifacts'
import { artimationSessionStamp } from '../../../artimation/artimationWorkspaceModel'
import { useArtimationRead } from '../../../artimation/useArtimationRead'
import { useAuthoringMutation } from '../../../artimation/useAuthoringMutation'
import { AuthoringReadState } from '../../../artimation/ArtimationAuthoringShared'

type Props = { organizationId: string; assessmentId: string; associatedIds: readonly string[]; onAssociated: () => Promise<void> }
export default function AssessmentApplicableArtifacts(props: Props) {
 const session = useArtySession(); const stamp = artimationSessionStamp(session)
 if (!stamp || session.context?.targetOrganizationId !== props.organizationId ||
     ![P.artifactView, P.assessmentView].every(p => session.context!.permissions.includes(p))) return null
 return <Inventory key={`${stamp}:${props.assessmentId}`} {...props}/>
}
function Inventory({ organizationId, assessmentId, associatedIds, onAssociated }: Props) {
 const session = useArtySession(); const canLink = session.context!.permissions.includes(P.artifactUpload)
 const [query,setQuery] = useState(''); const [page,setPage] = useState(1); const [method,setMethod] = useState(''); const [sort,setSort] = useState<'name' | 'lastUpdated'>('name')
 const [selected,setSelected] = useState<OrganizationArtifactLibraryItem | null>(null); const mutation = useAuthoringMutation()
 const loader = useCallback(async (target: string, signal: AbortSignal) => {
  const result = await listOrganizationArtifacts(target, { applicableAssessmentId: assessmentId, search: query, collectionMethod: method,
   page, pageSize: 25, sortField: sort, sortDirection: sort === 'lastUpdated' ? 'desc' : 'asc' }, signal)
  if (!Array.isArray(result.items) || !Number.isInteger(result.totalCount) || result.totalCount < 0 ||
      result.items.some(item => item.ownerOrganizationId !== target || !item.artifactId || item.isArchived || item.isDeleted)) throw new Error('Unexpected Assessment Artifact scope.')
  return result
 },[assessmentId,query,method,page,sort])
 const read = useArtimationRead(loader,true,JSON.stringify([assessmentId,query,method,page,sort]))
 const associate = () => void mutation.run(async signal => {
  if (!canLink || !selected) return
  const receipt = await linkOrganizationArtifactToAssessment(organizationId, selected.artifactId, assessmentId,
   { artifactVersionId: selected.currentFinalizedVersionId ?? null, assessmentFrameworkNodeIds: [], linkReason: 'Linked from Assessment Artifacts / Evidence workspace.' }, signal)
  if (receipt.assessmentId !== assessmentId || receipt.artifactId !== selected.artifactId) throw new Error('Unexpected association receipt.')
  if (!signal.aborted) { setSelected(null); read.reload(); await onAssociated() }
 })
 return <Stack spacing={2}>
  <Box sx={{display:'grid',gridTemplateColumns:{xs:'1fr',sm:'2fr 1fr'},gap:2}}>
   <Card variant="outlined"><CardContent><Typography variant="h6">Applicable Artifacts</Typography><Typography variant="h4" sx={{fontWeight:750}}>{read.data?.totalCount ?? (read.loading ? 'Loading' : 'Unavailable')}</Typography><Typography color="text.secondary">Current framework Objective mappings and governed Assessment applicability. Uncollected Artifacts are included.</Typography></CardContent></Card>
   <Card variant="outlined"><CardContent><Typography variant="h6">Assessment Associations</Typography><Typography variant="h4" sx={{fontWeight:750}}>{associatedIds.length}</Typography><Typography color="text.secondary">Canonical linked Artifacts. Linking preserves evidence history and does not mark evidence collected.</Typography></CardContent></Card>
  </Box>
  <Card variant="outlined"><CardContent><Stack spacing={2}>
   <Stack direction={{xs:'column',md:'row'}} spacing={1.5}>
    <TextField label="Search applicable Artifacts" value={query} onChange={e=>{setQuery(e.target.value);setPage(1)}} fullWidth/>
    <TextField select label="Collection method" value={method} onChange={e=>{setMethod(e.target.value);setPage(1)}} sx={{minWidth:190}}><MenuItem value="">All methods</MenuItem><MenuItem value="Automatic">Automatic</MenuItem><MenuItem value="Manual">Manual</MenuItem></TextField>
    <TextField select label="Sort applicable Artifacts" value={sort} onChange={e=>{setSort(e.target.value === 'lastUpdated' ? 'lastUpdated' : 'name');setPage(1)}} sx={{minWidth:190}}><MenuItem value="name">Name</MenuItem><MenuItem value="lastUpdated">Recently updated</MenuItem></TextField>
   </Stack>
   <AuthoringReadState {...read}/>
   {read.data && !read.data.items.length && <Alert severity="info">No active Artifacts match the current Assessment framework mappings and applicability. Review the Artifact mappings and Assessment scope.</Alert>}
   {read.data && read.data.items.length > 0 && <TableContainer tabIndex={0} role="region" aria-label="Applicable Assessment Artifacts" sx={{overflowX:'auto'}}><Table size="small" sx={{minWidth:780}}>
    <TableHead><TableRow><TableCell>Artifact</TableCell><TableCell>Type / collection</TableCell><TableCell>Artifact mappings</TableCell><TableCell>Assessment state</TableCell><TableCell>Evidence</TableCell><TableCell>Actions</TableCell></TableRow></TableHead>
    <TableBody>{read.data.items.map(item=><TableRow key={item.artifactId}>
     <TableCell><Button component={Link} to={`/artifacts/${encodeURIComponent(item.artifactId)}`} sx={{textAlign:'left',justifyContent:'flex-start',fontWeight:700}}>{item.name}</Button></TableCell>
     <TableCell>{item.artifactType}<Typography variant="body2" color="text.secondary">{item.collectionMethod}</Typography></TableCell>
     <TableCell>{item.objectiveMappingCount ?? 0}</TableCell>
     <TableCell><Chip size="small" variant="outlined" label={associatedIds.includes(item.artifactId) ? 'Associated' : 'Not associated'}/></TableCell>
     <TableCell>{item.currentFinalizedVersionId ? 'Finalized evidence available' : item.currentVersionId ? 'Evidence awaiting review' : 'Not collected'}</TableCell>
     <TableCell>{item.collectionMethod === 'Automatic' && <AssessmentArtimationCollectAction assessmentId={assessmentId} organizationId={organizationId} artifactId={item.artifactId}/>} {canLink && !associatedIds.includes(item.artifactId) && <Button onClick={()=>setSelected(item)} disabled={mutation.busy} aria-label={`Associate ${item.name}`}>Associate Artifact</Button>}{session.context!.permissions.includes(P.artimationAutomationView) && <Button component={Link} to={`/artifacts/${encodeURIComponent(item.artifactId)}?tab=automation`}>Configure automation</Button>}</TableCell>
    </TableRow>)}</TableBody>
   </Table></TableContainer>}
   <Stack direction="row" spacing={1} sx={{alignItems:'center',flexWrap:'wrap'}}><Button disabled={page===1 || read.loading} onClick={()=>setPage(p=>p-1)}>Previous applicable Artifacts</Button><Typography>Page {page}</Typography><Button disabled={!read.data || page*25>=read.data.totalCount || read.loading} onClick={()=>setPage(p=>p+1)}>Next applicable Artifacts</Button><Button onClick={read.reload}>Refresh applicable Artifacts</Button></Stack>
   {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
  </Stack></CardContent></Card>
  <Dialog open={Boolean(selected)} onClose={()=>{if(!mutation.busy)setSelected(null)}} fullWidth maxWidth="sm"><DialogTitle>Associate Artifact with this Assessment?</DialogTitle><DialogContent><Stack spacing={2} sx={{pt:1}}><Typography>{selected?.name}</Typography><Typography>ARTY resolves the mapped Objectives using the current Assessment framework and validated semantic version relationships.</Typography><Alert severity="info">This creates canonical associations. It does not collect evidence, change Assessment determinations, overwrite historical versions or create a duplicate Artifact.</Alert></Stack></DialogContent><DialogActions><Button onClick={()=>setSelected(null)} disabled={mutation.busy}>Cancel</Button><Button variant="contained" onClick={associate} disabled={mutation.busy || !canLink}>Associate Artifact</Button></DialogActions></Dialog>
 </Stack>
}