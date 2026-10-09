import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { changeConnectionStatus, createConnection, publishMicrosoftBrowserConnection, validateMicrosoftBrowserConnection, publishConnection, readConnection, readConnectionCapabilities, readConnections, readConnectionSources, readConnectionVersions, validateConnection, type Connection, type ConnectionCapabilities, type PublicConfiguration } from '../../services/api/artimationConnections'
import { artimationRoot, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
function authorized(session: ReturnType<typeof useArtySession>) { return Boolean(artimationSessionStamp(session) && session.context?.permissions.includes(P.artimationConnectionView)) }
export default function ArtimationConnectionsPage() {
  const session = useArtySession()
  if (!authorized(session)) return <Alert severity="info">Authentication Source viewing permission is required in the active Organization workspace.</Alert>
  return <Connections key={artimationSessionStamp(session)} />
}
function Connections({ onOpen }: { onOpen?: (id: string) => void }) {
  const session = useArtySession(); const navigate = useNavigate(); const target = session.context!.targetOrganizationId
  const [query, setQuery] = useState(''); const [filter, setFilter] = useState(''); const [status, setStatus] = useState(''); const [skip, setSkip] = useState(0)
  const [open, setOpen] = useState(false); const [key, setKey] = useState(''); const [service, setService] = useState('')
  const loader = useCallback((owner: string, signal: AbortSignal) => readConnections(owner, signal, skip, filter, status), [skip, filter, status])
  const read = useArtimationRead(loader, true); const capabilities = useArtimationRead(readConnectionCapabilities, true); const mutation = useAuthoringMutation()
  return <Stack spacing={2}>
    <Stack direction="row" useFlexGap sx={{ gap: 2, flexWrap: 'wrap', justifyContent: 'space-between' }}><Typography variant="h6">Authentication Sources</Typography>
      {session.context!.permissions.includes(P.artimationConnectionCreate) && <Button variant="contained" onClick={() => setOpen(true)}>Create Authentication Source</Button>}</Stack>
    <Stack component="form" direction={{ xs: 'column', sm: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}>
      <TextField fullWidth label="Search Authentication Sources" value={query} onChange={event => setQuery(event.target.value)} slotProps={{ htmlInput: { maxLength: 256 } }} />
      <TextField select label="Authentication Source status" value={status} sx={{ minWidth: 180 }} onChange={event => { setStatus(event.target.value); setSkip(0) }}><MenuItem value="">All statuses</MenuItem>
        {capabilities.data?.statuses.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField><Button type="submit">Search</Button><Button onClick={read.reload}>Refresh</Button></Stack>
    <AuthoringReadState {...read} /><AuthoringReadState {...capabilities} />
    {read.data?.totalCount === 0 && <Alert severity="info">No Authentication Sources match the current workspace search.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent>{onOpen ? <Button sx={{ color: 'primary.dark' }} onClick={() => onOpen(item.id)}>{item.key}</Button> : <Typography variant="h6" component={Link} to={`${artimationRoot}/connections/${item.id}`}>{item.key}</Typography>}
      <Typography>{item.serviceType} · {item.status}</Typography><Typography color="text.secondary">{item.currentPublishedVersionNumber ? `Current version ${item.currentPublishedVersionNumber}` : 'No published version'}</Typography></CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} Authentication Sources</Typography>
      <Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
    <Dialog open={open} onClose={() => !mutation.busy && setOpen(false)} fullWidth maxWidth="sm"><DialogTitle>Create Authentication Source</DialogTitle><DialogContent><Stack spacing={2} sx={{ pt: 1 }}>
      <TextField label="Source name" value={key} onChange={event => setKey(event.target.value)} slotProps={{ htmlInput: { maxLength: 128 } }} />
      <TextField label="Service type" value={service} onChange={event => setService(event.target.value)} helperText="Use the stable service key required by the published Recipe." slotProps={{ htmlInput: { maxLength: 128 } }} />
      {mutation.message && <Alert severity="error">{mutation.message}</Alert>}</Stack></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setOpen(false)}>Cancel</Button>
      <Button disabled={mutation.busy || !key.trim() || !service.trim()} onClick={() => void mutation.run(async signal => { const created = await createConnection(target, { key: key.trim(), serviceType: service.trim() }, signal); if (!signal.aborted) { setOpen(false); if (onOpen) onOpen(created.id); else navigate(`${artimationRoot}/connections/${created.id}`) } })}>Create</Button></DialogActions></Dialog>
  </Stack>
}
export function ArtimationConnectionDetailPage() {
  const session = useArtySession(); const { connectionId = '' } = useParams()
  if (!authorized(session)) return <Alert severity="info">Authentication Source viewing permission is required in the active Organization workspace.</Alert>
  return <ConnectionDetail key={`${artimationSessionStamp(session)}:${connectionId}`} id={connectionId} />
}
function ConnectionDetail({ id, embedded = false }: { id: string; embedded?: boolean }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readConnection(target, id, signal), [id])
  const read = useArtimationRead(loader, true); const capabilities = useArtimationRead(readConnectionCapabilities, true)
  return <Stack spacing={2}>{!embedded && <Button component={Link} to={`${artimationRoot}/connections`}>Back to Authentication Sources</Button>}<AuthoringReadState {...read} /><AuthoringReadState {...capabilities} />
    {read.data && capabilities.data && <ConnectionBody key={read.data.concurrencyToken} connection={read.data} capabilities={capabilities.data} reload={read.reload} verified={!read.error && !capabilities.error} />}</Stack>
}
function ConnectionBody({ connection, capabilities, reload, verified }: { connection: Connection; capabilities: ConnectionCapabilities; reload: () => void; verified: boolean }) {
  const session = useArtySession(); const permissions = session.context!.permissions; const target = session.context!.targetOrganizationId; const id = connection.id
  const can = (permission: string) => verified && permissions.includes(permission)
  const [versionSkip, setVersionSkip] = useState(0); const [sourceSkip, setSourceSkip] = useState(0); const [source, setSource] = useState('')
  const [mode, setMode] = useState<'source' | 'public' | 'microsoftBrowser'>(connection.serviceType==='browser.microsoft-entra' && capabilities.microsoftBrowserProfileAvailable ? 'microsoftBrowser' : 'source'); const [cloud, setCloud] = useState(capabilities.cloudEnvironments[0] ?? '')
  const [hosts, setHosts] = useState(''); const [scopes, setScopes] = useState(''); const [files, setFiles] = useState(''); const [registry, setRegistry] = useState('')
  const [validation, setValidation] = useState<{ identity: string; connectivity: string; fingerprint: string } | null>(null)
  const [confirm, setConfirm] = useState<'activate' | 'disable' | 'retire' | 'publish' | null>(null)
  const mutation = useAuthoringMutation()
  const versionLoader = useCallback((owner: string, signal: AbortSignal) => readConnectionVersions(owner, id, signal, versionSkip), [id, versionSkip]); const history = useArtimationRead(versionLoader, true)
  const sourceLoader = useCallback((owner: string, signal: AbortSignal) => readConnectionSources(owner, signal, sourceSkip), [sourceSkip]); const sources = useArtimationRead(sourceLoader, mode === 'source' && connection.status !== 'Retired' && (can(P.artimationConnectionValidate) || can(P.artimationConnectionPublish)))
  const selected = sources.data?.items.find(item => `${item.sourceId}:${item.sourceVersionId}` === source)
  const lines = (value: string) => value.split(/\r?\n/).map(item => item.trim()).filter(Boolean)
  const configuration: PublicConfiguration | { sourceId: string; sourceVersionId: string } = mode === 'source'
    ? { sourceId: selected?.sourceId ?? '', sourceVersionId: selected?.sourceVersionId ?? '' }
    : { cloudEnvironment: cloud, authenticationMode: capabilities.publicAuthenticationMode, approvedHosts: lines(hosts), approvedScopes: lines(scopes), approvedFileRoots: lines(files), approvedRegistryRoots: lines(registry), metadataJson: '{}' }
  const identity = JSON.stringify([mode, connection.concurrencyToken, configuration]); const ready = mode === 'microsoftBrowser' ? Boolean(capabilities.microsoftBrowserProfileAvailable && connection.serviceType==='browser.microsoft-entra') : mode === 'source' ? Boolean(selected) : Boolean(cloud)
  const mutable = connection.status !== 'Retired'; const publishing = can(P.artimationConnectionPublish) && can(P.artimationConnectionActivate)
  return <Stack spacing={3}>
    <Stack spacing={1}><Typography variant="h5">{connection.key}</Typography><Typography>{connection.serviceType} · {connection.status} · {connection.currentPublishedVersionNumber ? `Version ${connection.currentPublishedVersionNumber}` : 'No published version'}</Typography>
      <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}><Button disabled={mutation.busy} onClick={reload}>Reload server version</Button>
        {mutable && connection.status !== 'Active' && connection.currentPublishedVersionNumber && can(P.artimationConnectionActivate) ? <Button disabled={mutation.busy} onClick={() => setConfirm('activate')}>Activate Connection</Button> : null}
        {mutable && connection.status !== 'Disabled' && can(P.artimationConnectionDisable) && <Button disabled={mutation.busy} onClick={() => setConfirm('disable')}>Disable Connection</Button>}
        {mutable && can(P.artimationConnectionRetire) && <Button color="error" disabled={mutation.busy} onClick={() => setConfirm('retire')}>Retire Connection</Button>}</Stack></Stack>
    {mutation.message && <Alert severity="error">{mutation.message} Reload the server state to reconcile an uncertain result.</Alert>}
    {mutable && (can(P.artimationConnectionValidate) || publishing) && <Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h6">New immutable configuration</Typography>
      <TextField select label="Configuration origin" value={mode} disabled={mutation.busy} onChange={event => { setMode(event.target.value as 'source' | 'public' | 'microsoftBrowser'); setValidation(null) }}>
        {connection.serviceType==='browser.microsoft-entra' && capabilities.microsoftBrowserProfileAvailable && <MenuItem value="microsoftBrowser">Microsoft browser sign-in</MenuItem>}
        <MenuItem value="source">Approved application source</MenuItem><MenuItem value="public">Public configuration without credentials</MenuItem></TextField>
      {mode === 'microsoftBrowser' ? <Alert severity="info">Use this organization's existing approved Microsoft directory. ARTY supplies the destination and identity settings. When prompted, complete Microsoft sign-in in the local Browser runner. Credentials and authentication screens are never stored as evidence.</Alert> : mode === 'source' ? <><AuthoringReadState {...sources} /><TextField select label="Approved application source version" value={selected ? source : ''} disabled={mutation.busy || !sources.data?.items.length} onChange={event => setSource(event.target.value)}>
        <MenuItem value="" disabled>Select a governed source</MenuItem>{sources.data?.items.map(item => <MenuItem key={`${item.sourceId}:${item.sourceVersionId}`} value={`${item.sourceId}:${item.sourceVersionId}`}>{item.applicationName} · Version {item.sourceVersionNumber} · {item.cloudEnvironment}</MenuItem>)}</TextField>
        {sources.data?.totalCount === 0 && <Alert severity="info">No approved application sources are available. Configure the source through the established application onboarding workflow.</Alert>}
        {sources.data && <Stack direction="row" spacing={1}><Button disabled={mutation.busy || !sourceSkip} onClick={() => { setSourceSkip(Math.max(0, sourceSkip - 25)); setSource('') }}>Previous sources</Button><Button disabled={mutation.busy || sourceSkip + sources.data.items.length >= sources.data.totalCount} onClick={() => { setSourceSkip(sourceSkip + 25); setSource('') }}>Next sources</Button></Stack>}</>
        : <><Alert severity="info">This configuration contains no credential or identity authority. Authentication requires an approved application source.</Alert>
          <TextField select label="Cloud environment" value={cloud} disabled={mutation.busy} onChange={event => setCloud(event.target.value)}>{capabilities.cloudEnvironments.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
          {([['Approved hosts', hosts, setHosts], ['Approved scopes', scopes, setScopes], ['Approved file roots', files, setFiles], ['Approved registry roots', registry, setRegistry]] as const).map(([label, value, set]) => <TextField key={label} label={label} value={value} disabled={mutation.busy} onChange={event => set(event.target.value)} multiline minRows={2} helperText="One approved value per line. Server policy validates every value." slotProps={{ htmlInput: { maxLength: 8192 } }} />)}</>}
      {validation?.identity === identity && <Alert severity="info">Configuration passed server validation. Connectivity: {validation.connectivity}. This does not establish successful provider access.</Alert>}
      <Stack direction="row" spacing={2}>{can(P.artimationConnectionValidate) && <Button disabled={mutation.busy || !ready} onClick={() => void mutation.run(async signal => { const result = mode==='microsoftBrowser' ? await validateMicrosoftBrowserConnection(target,id,signal) : await validateConnection(target, id, configuration, signal); if (!signal.aborted) setValidation(result.configurationValid ? { identity, connectivity: result.connectivityStatus, fingerprint: result.fingerprint } : null) })}>Validate configuration</Button>}
        {publishing && <Button variant="contained" disabled={mutation.busy || !ready || validation?.identity !== identity} onClick={() => setConfirm('publish')}>Publish and activate version</Button>}</Stack>
    </Stack></CardContent></Card>}
    <Stack spacing={2}><Typography variant="h6">Immutable version history</Typography><AuthoringReadState {...history} />
      {history.data?.totalCount === 0 && <Alert severity="info">No versions have been published.</Alert>}
      {history.data?.items.map(version => <Card key={version.connectionVersionId} variant="outlined"><CardContent><Typography variant="h6">Version {version.versionNumber}</Typography><Typography>{version.cloudEnvironment} · {version.authenticationMode}</Typography>
        {([['Hosts', version.approvedHosts], ['Scopes', version.approvedScopes], ['File roots', version.approvedFileRoots], ['Registry roots', version.approvedRegistryRoots]] as const).map(([label, values]) => values.length > 0 && <Typography key={label} sx={{ overflowWrap: 'anywhere' }}>{label}: {values.join(', ')}</Typography>)}
        <Typography variant="body2" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>Fingerprint: {version.fingerprint}</Typography></CardContent></Card>)}
      {history.data && <Stack direction="row" spacing={1}><Button disabled={!versionSkip} onClick={() => setVersionSkip(Math.max(0, versionSkip - 25))}>Previous versions</Button><Typography>{history.data.totalCount} versions</Typography><Button disabled={versionSkip + history.data.items.length >= history.data.totalCount} onClick={() => setVersionSkip(versionSkip + 25)}>Next versions</Button></Stack>}
    </Stack>
    <Dialog open={confirm !== null} onClose={() => !mutation.busy && setConfirm(null)} fullWidth maxWidth="sm"><DialogTitle>{confirm === 'publish' ? 'Publish and activate immutable version?' : `${confirm ? confirm[0].toUpperCase() + confirm.slice(1) : ''} Connection?`}</DialogTitle>
      <DialogContent><Typography>{confirm === 'publish' ? 'The new version becomes active. New runs must use the current governed configuration.' : 'This changes execution availability for the current Target Organization. Historical versions and run provenance remain preserved.'}</Typography></DialogContent>
      <DialogActions><Button disabled={mutation.busy} onClick={() => setConfirm(null)}>Back</Button><Button disabled={mutation.busy || !verified} onClick={() => void mutation.run(async signal => {
        if (!confirm || !verified) return
        if (confirm === 'publish') {
          if(mode==='microsoftBrowser') {
            if(!validation || validation.identity!==identity)return
            await publishMicrosoftBrowserConnection(target,id,connection.concurrencyToken,validation.fingerprint,signal)
          } else await publishConnection(target, id, connection.concurrencyToken, configuration, signal)
        }
        else await changeConnectionStatus(target, id, confirm, connection.concurrencyToken, signal)
        if (!signal.aborted) { setConfirm(null); reload(); history.reload() }
      })}>Confirm</Button></DialogActions></Dialog>
  </Stack>
}
export function ArtifactConnectionConfiguration() {
  const session = useArtySession()
  if (!authorized(session)) return <Alert severity="info">Authentication Source viewing permission is required in the current Artifact workspace.</Alert>
  return <ArtifactConnections key={artimationSessionStamp(session)} />
}
function ArtifactConnections() {
  const [selected, setSelected] = useState<string | null>(null)
  return <Stack spacing={2}><Alert severity="info">Authentication Sources are reusable sign-in contexts managed by authorized administrators. Automated Artifacts select a saved source; ARTY pins its approved version and can continue compatible collections after one verified sign-in.</Alert>
    {selected ? <><Button onClick={() => setSelected(null)}>Back to Artifact Authentication Sources</Button><ConnectionDetail key={selected} id={selected} embedded /></> : <Connections onOpen={setSelected} />}
  </Stack>
}
