import { useCallback, useState } from 'react'
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readScriptList, readScriptVersions, type ScriptVersion } from '../../services/api/artimationAuthoring'
import { canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function GovernedScriptVersionPicker({ definitionId, versionId, disabled, select }: {
  definitionId: string; versionId: string; disabled: boolean; select: (version: ScriptVersion) => void
}) {
  const session = useArtySession(); const [skip, setSkip] = useState(0); const [selected, setSelected] = useState(definitionId)
  const allowed = canAuthorArtimation(session.context, P.artimationScriptView)
  const loader = useCallback((target: string, signal: AbortSignal) => readScriptList(target, signal, skip), [skip])
  const library = useArtimationRead(loader, allowed, skip)
  const versionsLoader = useCallback((target: string, signal: AbortSignal) => readScriptVersions(target, selected, signal), [selected])
  const versions = useArtimationRead(versionsLoader, allowed && Boolean(selected), selected)
  if (!allowed) return <Alert severity="info">Script Library view permission is required to select a governed Script version.</Alert>
  return <Stack spacing={1.5}><Typography variant="subtitle2" sx={{ fontWeight: 750 }}>Governed Script Library</Typography><AuthoringReadState {...library} />
    <TextField select label="Script Library script" value={library.data?.items.some(item => item.id === selected) ? selected : ''} disabled={disabled} onChange={event => setSelected(event.target.value)}><MenuItem value="" disabled>Choose a governed Script</MenuItem>{library.data?.items.filter(item => item.status !== 'Retired').map(item => <MenuItem value={item.id} key={item.id}>{item.key}</MenuItem>)}</TextField>
    {library.data && <Stack direction="row" spacing={1}><Button disabled={disabled || !skip} onClick={() => { setSkip(Math.max(0, skip - 25)); setSelected('') }}>Previous scripts</Button><Button disabled={disabled || skip + library.data.items.length >= library.data.totalCount} onClick={() => { setSkip(skip + 25); setSelected('') }}>Next scripts</Button></Stack>}
    <AuthoringReadState {...versions} />{selected && <TextField select label="Immutable Script version" value={versions.data?.some(item => item.scriptVersionId === versionId && item.scriptDefinitionId === definitionId) ? versionId : ''} disabled={disabled} onChange={event => { const version = versions.data?.find(item => item.scriptVersionId === event.target.value); if (version) select(version) }}><MenuItem value="" disabled>Select a published version</MenuItem>{versions.data?.map(item => <MenuItem key={item.scriptVersionId} value={item.scriptVersionId}>{item.name} · Version {item.versionNumber}</MenuItem>)}</TextField>}
    {versions.data?.length === 0 && <Alert severity="info">This Script has no published immutable versions.</Alert>}
    <Typography variant="body2" color="text.secondary">Script content stays in the governed library. The Recipe pins an immutable version; the server verifies ownership, hash and permission before execution.</Typography>
  </Stack>
}