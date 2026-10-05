import { useCallback, useState } from 'react'
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import type { ArtifactDefinitionDraft, ArtifactDefinitionRegistryState } from '../../services/api/artifactDefinitions'
import { automationSource, canEditAutomation, newAutomationDraft, readAutomationDraft, writeAutomation, type AutomationDraftItem } from '../../services/api/artimationAutomationAuthoring'
import { artimationRoot, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtimationAutomationDraftDetail() {
  const session = useArtySession(); const { definitionId } = useParams()
  if (!canEditAutomation(session.context)) return <Alert severity="info">Automation draft authoring requires an authorized owner context and automation/definition management permissions.</Alert>
  return <Detail key={`${artimationSessionStamp(session)}:${definitionId ?? 'new'}`} id={definitionId} />
}
function Detail({ id }: { id?: string }) {
  const session = useArtySession()
  const loader = useCallback((_target: string, signal: AbortSignal) => readAutomationDraft(session.context!, id!, signal), [session.context, id])
  const read = useArtimationRead(loader, Boolean(id), id ?? 'new')
  if (!id) return <Editor />
  return <><AuthoringReadState {...read} />{read.data && <Editor key={read.data.concurrencyToken} item={read.data} reload={read.reload} />}</>
}
function Editor({ item, reload }: { item?: AutomationDraftItem; reload?: () => void }) {
  const session = useArtySession(); const navigate = useNavigate(); const mutation = useAuthoringMutation()
  const [draft, setDraft] = useState<ArtifactDefinitionDraft>(item?.draft ?? newAutomationDraft()); const [key, setKey] = useState('')
  const [advanced, setAdvanced] = useState(JSON.stringify({ expectedEvidenceMetadataJson: draft.expectedEvidenceMetadataJson,
    customFieldSchemaRegistryId: draft.customFieldSchemaRegistryId, customFieldSchemaVersionNumber: draft.customFieldSchemaVersionNumber,
    effectiveFromUtc: draft.effectiveFromUtc, effectiveToUtc: draft.effectiveToUtc, frameworkMappings: draft.frameworkMappings, relationships: draft.relationships, applicability: draft.applicability }, null, 2))
  const [advancedError, setAdvancedError] = useState<string | null>(null)
  const retired = item?.status === 'Retired'; const disabled = mutation.busy || retired
  const dirty = !item || JSON.stringify(draft) !== JSON.stringify(item.draft)
  const change = <K extends keyof ArtifactDefinitionDraft>(field: K, value: ArtifactDefinitionDraft[K]) => setDraft(current => ({ ...current, [field]: value }))
  const updateAdvanced = (text: string) => {
    setAdvanced(text)
    try {
      const value = JSON.parse(text) as Record<string, unknown>
      const allowed = ['expectedEvidenceMetadataJson','customFieldSchemaRegistryId','customFieldSchemaVersionNumber','effectiveFromUtc','effectiveToUtc','frameworkMappings','relationships','applicability']
      if (!value || Array.isArray(value) || Object.keys(value).some(field => !allowed.includes(field)) || typeof value.expectedEvidenceMetadataJson !== 'string' || !Array.isArray(value.frameworkMappings) || !Array.isArray(value.relationships)) throw new Error()
      setDraft(current => ({ ...current, ...value })); setAdvancedError(null)
    } catch { setAdvancedError('Enter valid evidence, mapping and applicability configuration. Other fields are edited above.') }
  }
  const save = () => void mutation.run(async signal => {
    const state = await writeAutomation<ArtifactDefinitionRegistryState>(session.context!.targetOrganizationId,
      item ? `/${encodeURIComponent(item.id)}/draft` : '/drafts', item ? { expectedConcurrencyToken: item.concurrencyToken, draft }
        : { key: key.trim(), sourceType: automationSource(session.context!), draft }, signal, Boolean(item))
    if (!signal.aborted) { if (item) reload?.(); else navigate(`${artimationRoot}/automations/drafts/${state.id}`) }
  })
  const action = (operation: 'publish' | 'retire') => void mutation.run(async signal => {
    await writeAutomation(session.context!.targetOrganizationId, `/${encodeURIComponent(item!.id)}/${operation}`, { expectedConcurrencyToken: item!.concurrencyToken }, signal)
    if (!signal.aborted) reload?.()
  })
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/automations/drafts`} sx={{ alignSelf: 'flex-start' }}>Back to automation drafts</Button>
    <Typography variant="h6">{item ? item.draft?.name ?? item.key : 'Create Artifact automation'}</Typography>
    <Typography color="text.secondary">{item ? `${item.key} · ${item.sourceType} · ${item.status}` : `Source: ${automationSource(session.context!)}`}</Typography>
    {!item && <TextField label="Automation key" value={key} disabled={disabled} onChange={event => setKey(event.target.value)} />}
    <TextField label="Automation name" value={draft.name} disabled={disabled} onChange={event => change('name', event.target.value)} />
    <TextField label="Description" multiline value={draft.description ?? ''} disabled={disabled} onChange={event => change('description', event.target.value || null)} />
    <TextField label="Artifact type" value={draft.artifactType} disabled={disabled} onChange={event => change('artifactType', event.target.value)} />
    <TextField select label="Requirement level" value={draft.requirementLevel} disabled={disabled} onChange={event => change('requirementLevel', event.target.value)}><MenuItem value="Required">Required</MenuItem><MenuItem value="Optional">Optional</MenuItem></TextField>
    <TextField label="Collection instructions" multiline value={draft.collectionInstructions ?? ''} disabled={disabled} onChange={event => change('collectionInstructions', event.target.value || null)} />
    <TextField label="Published Recipe ID" value={draft.artimationDefinitionId ?? ''} disabled={disabled} onChange={event => change('artimationDefinitionId', event.target.value || null)} />
    <TextField label="Exact published Recipe version ID" value={draft.artimationVersionId ?? ''} disabled={disabled} onChange={event => change('artimationVersionId', event.target.value || null)} />
    <Alert severity="info">The server verifies the exact published Recipe in the authenticated source owner workspace. Saving preserves framework mappings, relationships, applicability and evidence schema configuration.</Alert>
    <TextField label="Advanced evidence and applicability configuration" multiline minRows={8} value={advanced} disabled={disabled} onChange={event => updateAdvanced(event.target.value)} error={Boolean(advancedError)} helperText={advancedError ?? 'Use exact server-backed identifiers for framework mappings, relationships and optional custom schemas.'} />
    {mutation.message && <Alert severity="error" action={reload && <Button color="inherit" onClick={reload}>Reload server version</Button>}>{mutation.message}</Alert>}
    <Stack direction="row" sx={{ gap: 2, flexWrap: 'wrap' }}><Button variant="contained" disabled={disabled || !dirty || Boolean(advancedError) || !draft.name.trim() || !draft.artifactType.trim() || !draft.artimationDefinitionId || !draft.artimationVersionId || (!item && !key.trim())} onClick={save}>{item ? 'Save automation draft' : 'Create automation draft'}</Button>
      {item && canEditAutomation(session.context, P.artimationAutomationPublish) && <Button disabled={disabled || dirty || Boolean(advancedError)} onClick={() => action('publish')}>Publish saved automation</Button>}
      {item && canEditAutomation(session.context, P.artimationAutomationDeactivate) && <Button color="warning" disabled={disabled} onClick={() => action('retire')}>Retire automation</Button>}
    </Stack>
  </Stack>
}
