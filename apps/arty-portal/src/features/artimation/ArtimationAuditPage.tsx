import { useCallback, useState } from 'react'
import { Alert, Button, Card, MenuItem, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readWorkspaceAudit } from '../../services/api/artimationOperations'
import { artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtimationAuditPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationAuditView)) return <Alert severity="info">Audit viewing permission is required.</Alert>
  return <Audit key={stamp} />
}
function Audit() {
  const [skip, setSkip] = useState(0); const [kind, setKind] = useState('')
  const loader = useCallback((target: string, signal: AbortSignal) => readWorkspaceAudit(target, signal, skip, kind), [skip, kind])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, kind]))
  return <Stack spacing={2}><Typography variant="h5" sx={{ fontWeight: 800 }}>Audit Log</Typography><Typography color="text.secondary">Server-recorded configuration, publication, execution, schedule, runner and evidence events in the authorized Target context.</Typography><Stack direction="row" spacing={2}><TextField select label="Audit category" value={kind} onChange={event => { setKind(event.target.value); setSkip(0) }} sx={{ minWidth: 220 }}><MenuItem value="">All categories</MenuItem>{['Artimation', 'Automation', 'Schedule', 'Run'].map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField><Button onClick={read.reload}>Refresh Audit Log</Button></Stack><AuthoringReadState {...read} />
    {read.data?.totalCount === 0 && <Alert severity="info">No audit events match this authorized scope.</Alert>}
    {read.data && read.data.items.length > 0 && <TableContainer component={Card} variant="outlined"><Table aria-label="Artimation Audit Log"><TableHead><TableRow>{['Occurred', 'Category', 'Event', 'Object/version', 'Actor'].map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead><TableBody>{read.data.items.map(item => <TableRow key={`${item.kind}:${item.id}`}><TableCell>{new Date(item.occurredAtUtc).toLocaleString()}</TableCell><TableCell>{item.kind}</TableCell><TableCell sx={{ overflowWrap: 'anywhere' }}>{item.eventType}</TableCell><TableCell sx={{ maxWidth: 250, overflowWrap: 'anywhere' }}>{item.objectId ?? '—'}{item.versionId && <Typography variant="body2">{item.versionId}</Typography>}</TableCell><TableCell sx={{ maxWidth: 220, overflowWrap: 'anywhere' }}>{item.actorOrganizationId ?? 'Not recorded'}</TableCell></TableRow>)}</TableBody></Table></TableContainer>}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous events</Button><Typography>{read.data.totalCount} events</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next events</Button></Stack>}
  </Stack>
}