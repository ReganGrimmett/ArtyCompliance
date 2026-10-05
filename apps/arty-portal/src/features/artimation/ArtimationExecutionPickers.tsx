import { useCallback, useState } from 'react'
import { Alert, Button, MenuItem, Stack, TextField } from '@mui/material'
import { apiClient } from '../../services/api/client'
import type { ArtimationAutomation, ArtimationPage } from '../../services/api/artimationWorkspace'
import type { AssessmentSummary } from '../../services/api/assessments'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export type AutomationSelection = { artifactDefinitionId: string; artifactDefinitionVersionId: string }
export function ArtimationAutomationPicker({ value, onChange, disabled = false }: { value: AutomationSelection; onChange: (value: AutomationSelection) => void; disabled?: boolean }) {
  const [skip, setSkip] = useState(0); const [query, setQuery] = useState(''); const [filter, setFilter] = useState('')
  const loader = useCallback(async (target: string, signal: AbortSignal) => {
    const { data } = await apiClient.get<ArtimationPage<ArtimationAutomation>>(`/api/organizations/${encodeURIComponent(target)}/artimation/automations`, { signal, params: { skip, take: 25, query: filter || undefined } })
    if (!Array.isArray(data.items) || data.items.some(item => !item.artifactDefinitionId || !item.artifactDefinitionVersionId)) throw new Error('Unexpected automation page.'); return data
  }, [skip, filter])
  const read = useArtimationRead(loader, true)
  const clear = () => onChange({ artifactDefinitionId: '', artifactDefinitionVersionId: '' })
  return <Stack spacing={2}><Stack direction="row" spacing={1}><TextField fullWidth label="Search published automations" value={query} disabled={disabled} onChange={event => setQuery(event.target.value)} slotProps={{ htmlInput: { maxLength: 256 } }} /><Button disabled={disabled} onClick={() => { setSkip(0); setFilter(query.trim()); clear() }}>Search automations</Button></Stack>
    <AuthoringReadState {...read} /><TextField select label="Artifact automation version" value={read.data?.items.some(item => item.artifactDefinitionVersionId === value.artifactDefinitionVersionId) ? value.artifactDefinitionVersionId : ''} disabled={disabled || !read.data?.items.length} onChange={event => {
      const item = read.data?.items.find(candidate => candidate.artifactDefinitionVersionId === event.target.value); onChange({ artifactDefinitionId: item?.artifactDefinitionId ?? '', artifactDefinitionVersionId: item?.artifactDefinitionVersionId ?? '' })
    }}><MenuItem value="" disabled>Select a published automation</MenuItem>{read.data?.items.map(item => <MenuItem key={item.artifactDefinitionVersionId} value={item.artifactDefinitionVersionId}>{item.name} · Version {item.versionNumber}</MenuItem>)}</TextField>
    {read.data?.totalCount === 0 && <Alert severity="info">No published automations match this Target workspace.</Alert>}
    {read.data && <Stack direction="row" spacing={1}><Button disabled={disabled || !skip} onClick={() => { setSkip(Math.max(0, skip - 25)); clear() }}>Previous automations</Button><Button disabled={disabled || skip + read.data.items.length >= read.data.totalCount} onClick={() => { setSkip(skip + 25); clear() }}>Next automations</Button></Stack>}</Stack>
}
export function ArtimationAssessmentPicker({ value, onChange, disabled = false }: { value: string | null; onChange: (value: string | null) => void; disabled?: boolean }) {
  const loader = useCallback(async (target: string, signal: AbortSignal) => {
    const { data } = await apiClient.get<AssessmentSummary[]>(`/api/organizations/${encodeURIComponent(target)}/assessments`, { signal }); if (!Array.isArray(data)) throw new Error('Unexpected Assessment list.'); return data
  }, [])
  const read = useArtimationRead(loader, true)
  return <Stack spacing={1}><AuthoringReadState {...read} /><TextField select label="Assessment evidence context" value={value && read.data?.some(item => item.id === value) ? value : ''} disabled={disabled || !read.data} onChange={event => onChange(event.target.value || null)} slotProps={{ formHelperText: { sx: { color: "text.secondary", "&.Mui-disabled": { color: "text.secondary" } } } }} helperText="An Assessment supplies governed evidence mappings. Organization runs do not establish Assessment evidence.">
    <MenuItem value="">Organization run without Assessment evidence mapping</MenuItem>{read.data?.filter(item => !item.isFinalized).map(item => <MenuItem key={item.id} value={item.id}>{item.name} · {item.status}</MenuItem>)}</TextField></Stack>
}