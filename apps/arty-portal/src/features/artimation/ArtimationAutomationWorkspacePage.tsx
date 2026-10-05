import { useCallback, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { readArtifactAutomationInventory } from '../../services/api/artifactAutomationExperience'
import { canReadArtimationOverview, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { buildArtifactWorkspaceRoute } from '../artifacts/models/artifactWorkspaceRouteModel'
export default function ArtimationAutomationWorkspacePage() {
  const session = useArtySession()
  if (!canReadArtimationOverview(session.context?.permissions)) return <Alert severity="info">Automation and Artifact viewing permissions are required.</Alert>
  return <Inventory key={artimationSessionStamp(session)} />
}
function Inventory() {
  const [query, setQuery] = useState(''); const [filter, setFilter] = useState(''); const [skip, setSkip] = useState(0)
  const loader = useCallback((target: string, signal: AbortSignal) => readArtifactAutomationInventory(target, signal, skip, filter), [skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter]))
  return <Stack spacing={2}>
    <Box><Typography variant="h5" sx={{ fontWeight: 800 }}>Automations</Typography><Typography color="text.secondary">Configured Artifact collections across the authorized Target workspace. Design and configuration belong to the originating Artifact.</Typography></Box>
    <Stack component="form" direction="row" spacing={1} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}><TextField fullWidth label="Search Artifact automations" value={query} onChange={event => setQuery(event.target.value)} /><Button type="submit">Search</Button></Stack>
    <AuthoringReadState {...read} />
    {read.data?.totalCount === 0 && <Card variant="outlined"><CardContent><Typography variant="h6">No Artifact automations configured</Typography><Typography color="text.secondary" sx={{ my: 1 }}>Open an existing automatic Artifact and choose its Automation tab to create or configure collection.</Typography><Button component={Link} to="/artifacts">Open Artifacts</Button></CardContent></Card>}
    {read.data && read.data.items.length > 0 && <TableContainer component={Card} variant="outlined"><Table aria-label="Artifact automations"><TableHead><TableRow>{['Artifact', 'Recipe/version', 'State', 'Schedule', 'Actions'].map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead><TableBody>{read.data.items.map(item => <TableRow key={item.artifactId}><TableCell><Typography component={Link} to={buildArtifactWorkspaceRoute(item.artifactId, 'automation')} sx={{ fontWeight: 750 }}>{item.artifactName}</Typography></TableCell><TableCell sx={{ overflowWrap: 'anywhere', maxWidth: 280 }}>{item.recipeVersionId ?? (item.recipeId ? 'Saved draft' : 'Not selected')}</TableCell><TableCell><Chip size="small" label={item.state} /></TableCell><TableCell>{item.scheduleExpression ?? 'Not scheduled'}</TableCell><TableCell><Button component={Link} to={buildArtifactWorkspaceRoute(item.artifactId, 'automation')}>Open Artifact Automation</Button></TableCell></TableRow>)}</TableBody></Table></TableContainer>}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} configured automations</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}