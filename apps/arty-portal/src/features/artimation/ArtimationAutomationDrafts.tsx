import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Stack, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { canEditAutomation, readAutomationDrafts } from '../../services/api/artimationAutomationAuthoring'
import { artimationRoot, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtimationAutomationDrafts() {
  const session = useArtySession()
  if (!canEditAutomation(session.context)) return <Alert severity="info">Automation draft authoring requires an authorized owner context and automation/definition management permissions.</Alert>
  return <Inventory key={artimationSessionStamp(session)} />
}
function Inventory() {
  const session = useArtySession(); const [query, setQuery] = useState(''); const [filter, setFilter] = useState(''); const [skip, setSkip] = useState(0)
  const loader = useCallback((_target: string, signal: AbortSignal) => readAutomationDrafts(session.context!, signal, skip, filter), [session.context, skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter]))
  return <Stack spacing={2}><Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap', justifyContent: 'space-between' }}>
    <Typography variant="h6">Artifact automation drafts</Typography><Button variant="contained" component={Link} to={`${artimationRoot}/automations/drafts/new`}>Create automation</Button></Stack>
    <Stack component="form" direction="row" sx={{ gap: 2 }} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}>
      <TextField fullWidth label="Search automation keys" value={query} onChange={event => setQuery(event.target.value)} /><Button type="submit">Search</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No automation drafts match this workspace search.</Alert>}
    {read.data?.items.map(item => <Card variant="outlined" key={item.id}><CardContent><Typography variant="h6" component={Link} to={`${artimationRoot}/automations/drafts/${item.id}`}>{item.draft?.name ?? item.key}</Typography>
      <Typography color="text.secondary">{item.key} · {item.sourceType} · {item.status}</Typography></CardContent></Card>)}
    {read.data && <Stack direction="row" sx={{ gap: 2, alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous drafts</Button>
      <Typography>{read.data.totalCount} drafts</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next drafts</Button></Stack>}
  </Stack>
}
