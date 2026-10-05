import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useNavigate } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { authoringWrite, readRecipeList, type DefinitionState } from '../../services/api/artimationAuthoring'
import { artimationRoot, artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtimationRecipeInventory() {
  const session = useArtySession()
  if (!canAuthorArtimation(session.context, P.artimationAutomationView)) return <Alert severity="info">Recipe authoring is available in the direct source owner workspace.</Alert>
  return <Inventory key={artimationSessionStamp(session)} />
}
function Inventory() {
  const session = useArtySession(); const navigate = useNavigate()
  const [query, setQuery] = useState(''); const [filter, setFilter] = useState(''); const [skip, setSkip] = useState(0)
  const [create, setCreate] = useState(false); const [key, setKey] = useState(''); const [sourceType, setSourceType] = useState('Organization')
  const loader = useCallback((target: string, signal: AbortSignal) => readRecipeList(target, signal, skip, filter), [skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter])); const mutation = useAuthoringMutation()
  return <Stack spacing={2}>
    <Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap', justifyContent: 'space-between' }}><Typography variant="h6">Recipes</Typography>
      {canAuthorArtimation(session.context, P.artimationAutomationEdit) && <Button variant="contained" onClick={() => setCreate(true)}>Create Recipe</Button>}</Stack>
    <Stack component="form" direction="row" sx={{ gap: 2 }} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}>
      <TextField fullWidth label="Search Recipes" value={query} onChange={event => setQuery(event.target.value)} /><Button type="submit">Search</Button></Stack>
    <AuthoringReadState {...read} />
    {read.data?.totalCount === 0 && <Alert severity="info">No Recipes match this workspace search.</Alert>}
    {read.data?.items.map(item => <Card key={item.state.id} variant="outlined"><CardContent>
      <Typography variant="h6" component={Link} to={`${artimationRoot}/recipes/${item.state.id}`}>{item.name}</Typography>
      <Typography color="text.secondary">{item.state.key} · {item.state.status} · {item.runnerType ?? 'No saved draft'}</Typography>
      {item.description && <Typography sx={{ mt: 1 }}>{item.description}</Typography>}
    </CardContent></Card>)}
    {read.data && <Stack direction="row" sx={{ gap: 2, alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button>
      <Typography>{read.data.totalCount} Recipes</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
    <Dialog open={create} onClose={() => !mutation.busy && setCreate(false)} fullWidth maxWidth="sm"><DialogTitle>Create Recipe</DialogTitle>
      <DialogContent><Stack spacing={2} sx={{ pt: 1 }}><TextField label="Recipe key" value={key} onChange={event => setKey(event.target.value)} helperText="Use a stable lowercase key." />
        <TextField select label="Source type" value={sourceType} onChange={event => setSourceType(event.target.value)}><MenuItem value="Organization">Organization</MenuItem><MenuItem value="Provider">Provider</MenuItem></TextField>
        {mutation.message && <Alert severity="error">{mutation.message}</Alert>}</Stack></DialogContent>
      <DialogActions><Button disabled={mutation.busy} onClick={() => setCreate(false)}>Cancel</Button><Button disabled={mutation.busy || !key.trim()} onClick={() => void mutation.run(async signal => {
        const created = await authoringWrite<DefinitionState>(session.context!.targetOrganizationId, 'recipes', undefined, '', { key: key.trim(), sourceType }, signal)
        if (!signal.aborted) navigate(`${artimationRoot}/recipes/${created.id}`)
      })}>Create</Button></DialogActions></Dialog>
  </Stack>
}
