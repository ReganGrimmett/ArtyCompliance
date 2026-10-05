import { useCallback, useState } from 'react'
import { Alert, Autocomplete, Button, Card, CardContent, Stack, TextField, Tooltip, Typography } from '@mui/material'
import InfoOutlined from '@mui/icons-material/InfoOutlined'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { getAssessmentArtifactScope, saveAssessmentArtifactScope } from '../../services/api/assessmentArtifactScope'
import { artimationSessionStamp } from '../artimation/artimationWorkspaceModel'
import { useArtimationRead } from '../artimation/useArtimationRead'
import { useAuthoringMutation } from '../artimation/useAuthoringMutation'
import { AuthoringReadState } from '../artimation/ArtimationAuthoringShared'
type Props = { organizationId:string;assessmentId:string;assessmentConcurrencyToken:string;isFinalized:boolean;onChanged:()=>Promise<void> }
export default function AssessmentArtifactScopePanel(props:Props) {
 const session=useArtySession();const stamp=artimationSessionStamp(session)
 if(!stamp || session.context?.targetOrganizationId!==props.organizationId || ![P.assessmentView,P.applicabilityView].every(p=>session.context!.permissions.includes(p))) return null
 return <Scope key={`${stamp}:${props.assessmentId}`} {...props}/>
}
function Scope({organizationId,assessmentId,isFinalized,onChanged}:Props) {
 const session=useArtySession();const editable=!isFinalized && session.context!.permissions.includes(P.applicabilityScopeManage)
 const loader=useCallback(async (target:string,signal:AbortSignal)=>{
  const result=await getAssessmentArtifactScope(target,assessmentId,signal)
  if(result.targetOrganizationId!==target || result.assessmentId!==assessmentId || !result.concurrencyToken || !Array.isArray(result.definitions) || !Array.isArray(result.selections) ||
    result.definitions.some(d=>d.targetOrganizationId!==target || d.values.some(v=>v.targetOrganizationId!==target || v.definitionId!==d.id)))throw new Error('Unexpected Assessment scope.')
  return result
 },[assessmentId])
 const read=useArtimationRead(loader,true,assessmentId);const mutation=useAuthoringMutation()
 const [draft,setDraft]=useState<Record<string,string[]>|null>(null);const [saved,setSaved]=useState(false)
 const data=read.data
 const selections=draft ?? Object.fromEntries((data?.definitions ?? []).map(d=>[d.id,(data?.selections ?? []).filter(s=>s.definitionId===d.id && s.available).map(s=>s.valueId)]))
 const save=()=>void mutation.run(async signal=>{
  if(!editable || !data || !draft)return
  const result=await saveAssessmentArtifactScope(organizationId,assessmentId,data.concurrencyToken,Object.entries(draft).map(([definitionId,valueIds])=>({definitionId,valueIds})),signal)
  if(result.assessmentId!==assessmentId || !result.concurrencyToken)throw new Error('Unexpected scope receipt.')
  if(!signal.aborted){setDraft(null);setSaved(true);read.reload();await onChanged()}
 })
 return <Card variant="outlined" id="assessment-artifact-scope"><CardContent><Stack spacing={2}>
  <Stack direction="row" spacing={1} sx={{alignItems:'center'}}><Typography variant="h6">Assessment Scope</Typography><Tooltip title="Select the environments this Assessment covers. Choices come from this Organization's Artifact Settings. Multiple values can be selected in every category. An Artifact matches at least one selected value in each of its configured categories; an empty category does not match a restricted Artifact." describeChild><Button aria-label="Help about Assessment scope" sx={{minWidth:36}}><InfoOutlined/></Button></Tooltip></Stack>
  <Typography color="text.secondary">Service Agreements, Technologies, device types and other configured applicability categories use the same choices as Artifact Settings. Values within a category are alternatives; all categories configured on an Artifact must match.</Typography>
  {session.context!.permissions.includes(P.artifactView) && <Button component={Link} to="/artifacts?view=settings&settingsTab=applicability" sx={{alignSelf:'flex-start'}}>View Artifact applicability settings</Button>}
  <AuthoringReadState {...read}/>
  {data && data.definitions.length===0 && <Alert severity="info">No active applicability categories are configured. Configure them in Artifact Settings before selecting Assessment scope.</Alert>}
  {data?.selections.some(s=>!s.available) && <Alert severity="warning">Some historical scope values are no longer active. They remain in scope history but cannot establish current applicability. Review and save the active scope.</Alert>}
  {data?.definitions.map(definition=><Autocomplete key={definition.id} multiple disableCloseOnSelect disabled={!editable || mutation.busy}
   options={definition.values.filter(v=>v.isActive && !v.isArchived)} getOptionLabel={v=>v.name} isOptionEqualToValue={(a,b)=>a.id===b.id}
   value={definition.values.filter(v=>(selections[definition.id] ?? []).includes(v.id) && v.isActive && !v.isArchived)}
   onChange={(_,values)=>{setDraft({...selections,[definition.id]:values.map(v=>v.id)});setSaved(false)}}
   renderInput={params=><TextField {...params} sx={{'& .MuiFormHelperText-root, & .MuiFormHelperText-root.Mui-disabled':{color:'text.secondary',fontSize:'0.875rem'}}} label={definition.name} helperText={definition.description || 'Select all values covered by this Assessment. No selection means this category is outside scope.'}/>}/>)}
  {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}{saved && <Alert severity="success">Assessment scope saved. Artifact applicability will use these persisted selections.</Alert>}
  <Stack direction="row" spacing={1}><Button variant="contained" onClick={save} disabled={!editable || !draft || mutation.busy || !data}>Save Assessment Scope</Button><Button onClick={()=>{setDraft(null);setSaved(false);read.reload()}} disabled={mutation.busy}>Reload scope</Button></Stack>
  {isFinalized && <Alert severity="info">Finalized Assessment scope is read only.</Alert>}
 </Stack></CardContent></Card>
}