import { useCallback, useState } from 'react'
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readCollectionConnection, saveCollectionConnection } from '../../services/api/assessmentArtimationCollection'
import { readTestConnections } from '../../services/api/artimationRecipeTests'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtifactCollectionConnectionPanel({ artifactId, editable, onSaved }: { artifactId: string; editable: boolean; onSaved: () => void }) {
 const session=useArtySession(); const target=session.context!.targetOrganizationId
 const allowed=session.context!.permissions.includes(P.artimationConnectionView)
 const [selection,setSelection]=useState(''); const [query,setQuery]=useState(''); const [skip,setSkip]=useState(0)
 const loader=useCallback((owner:string,signal:AbortSignal)=>readCollectionConnection(owner,artifactId,signal),[artifactId])
 const saved=useArtimationRead(loader,allowed,artifactId)
 const listLoader=useCallback((owner:string,signal:AbortSignal)=>readTestConnections(owner,signal,skip,query),[skip,query])
 const list=useArtimationRead(listLoader,allowed,JSON.stringify([skip,query])); const mutation=useAuthoringMutation()
 const submit=()=>void mutation.run(async signal=>{
  if(!editable || !selection || !saved.data)return
  await saveCollectionConnection(target,artifactId,saved.data.concurrencyToken,selection,signal)
  if(!signal.aborted){saved.reload();onSaved()}
 })
 if(!allowed)return null
 return <Stack spacing={2} sx={{py:2}}><Typography variant="h6">Collection Connection</Typography><Typography color="text.secondary">Select the governed Connection used by this Artifact's Collect Now actions. ARTY pins its published version when each execution is admitted.</Typography>
  <AuthoringReadState {...saved}/><AuthoringReadState {...list}/>
  <Alert severity="info">{saved.data?.connectionName ? `Saved Connection: ${saved.data.connectionName}` : 'No collection Connection is saved for this Artifact.'}</Alert>
  {editable && <>
   <TextField label="Search collection Connections" value={query} disabled={mutation.busy} onChange={e=>{setQuery(e.target.value);setSkip(0);setSelection('')}}/>
   <TextField select label="Default collection Connection" value={list.data?.items.some(x=>x.id===selection)?selection:''} disabled={mutation.busy || !list.data?.items.length} onChange={e=>setSelection(e.target.value)}>
    <MenuItem value="" disabled>Select a published Connection</MenuItem>{list.data?.items.map(item=><MenuItem key={item.id} value={item.id}>{item.key} · {item.serviceType}</MenuItem>)}
   </TextField>
   <Stack direction="row" spacing={1}><Button disabled={mutation.busy || skip===0} onClick={()=>{setSkip(Math.max(0,skip-25));setSelection('')}}>Previous collection Connections</Button><Button disabled={mutation.busy || !list.data || skip+list.data.items.length>=list.data.totalCount} onClick={()=>{setSkip(skip+25);setSelection('')}}>Next collection Connections</Button></Stack>
   <Button variant="contained" disabled={mutation.busy || !selection || !saved.data} onClick={submit}>Save collection Connection</Button>
  </>}
  {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
 </Stack>
}