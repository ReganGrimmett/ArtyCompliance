import { useCallback, useState } from 'react'
import { Alert, Button, MenuItem, Stack, TextField } from '@mui/material'
import { readTestConnections, readTestConnectionVersions } from '../../services/api/artimationRecipeTests'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export type ConnectionSelection = { connectionId: string; connectionVersionId: string }
export default function ArtimationTestConnectionPicker({ value, onChange, disabled = false, serviceType = '', labelPrefix = 'Test' }: {
  value: ConnectionSelection; onChange: (value: ConnectionSelection) => void; disabled?: boolean; serviceType?: string; labelPrefix?: string
}) {
  const [query, setQuery] = useState(''); const [skip, setSkip] = useState(0); const [versionSkip, setVersionSkip] = useState(0)
  const loader = useCallback((target: string, signal: AbortSignal) => readTestConnections(target, signal, skip, query, serviceType), [skip, query, serviceType])
  const list = useArtimationRead(loader, true, JSON.stringify([skip, query, serviceType]))
  const versionLoader = useCallback((target: string, signal: AbortSignal) => readTestConnectionVersions(target, value.connectionId, signal, versionSkip), [value.connectionId, versionSkip])
  const versions = useArtimationRead(versionLoader, Boolean(value.connectionId), JSON.stringify([value.connectionId, versionSkip]))
  const clear = () => onChange({ connectionId: '', connectionVersionId: '' })
  return <Stack spacing={2}>
    <TextField label={`Search ${labelPrefix.toLowerCase()} Connections`} value={query} disabled={disabled} onChange={event => { setQuery(event.target.value); setSkip(0); setVersionSkip(0); clear() }} />
    <AuthoringReadState {...list} />
    {list.data?.items.length === 0 && <Alert severity="info">No active Connections match this workspace and service.</Alert>}
    <TextField select label={`${labelPrefix} Connection`} value={list.data?.items.some(item => item.id === value.connectionId) ? value.connectionId : ''} disabled={disabled || !list.data?.items.length}
      onChange={event => { setVersionSkip(0); onChange({ connectionId: event.target.value, connectionVersionId: '' }) }}>
      <MenuItem value="" disabled>Select an active Connection</MenuItem>
      {list.data?.items.map(item => <MenuItem key={item.id} value={item.id}>{item.key} · {item.serviceType}</MenuItem>)}
    </TextField>
    {list.data && <Stack direction="row" spacing={1}><Button disabled={disabled || !skip} onClick={() => { setSkip(Math.max(0, skip - 25)); clear() }}>Previous Connections</Button>
      <Button disabled={disabled || skip + list.data.items.length >= list.data.totalCount} onClick={() => { setSkip(skip + 25); clear() }}>Next Connections</Button></Stack>}
    {value.connectionId && <><AuthoringReadState {...versions} />
      <TextField select label={`${labelPrefix} Connection version`} value={versions.data?.items.some(item => item.connectionVersionId === value.connectionVersionId) ? value.connectionVersionId : ''} disabled={disabled || !versions.data?.items.length}
        onChange={event => onChange({ connectionId: value.connectionId, connectionVersionId: event.target.value })}>
        <MenuItem value="" disabled>Select an immutable version</MenuItem>
        {versions.data?.items.map(item => <MenuItem key={item.connectionVersionId} value={item.connectionVersionId}>Version {item.versionNumber} · {item.cloudEnvironment}</MenuItem>)}
      </TextField>
      {versions.data && <Stack direction="row" spacing={1}><Button disabled={disabled || !versionSkip} onClick={() => { setVersionSkip(Math.max(0, versionSkip - 25)); onChange({ ...value, connectionVersionId: '' }) }}>Previous versions</Button>
        <Button disabled={disabled || versionSkip + versions.data.items.length >= versions.data.totalCount} onClick={() => { setVersionSkip(versionSkip + 25); onChange({ ...value, connectionVersionId: '' }) }}>Next versions</Button></Stack>}
    </>}
  </Stack>
}