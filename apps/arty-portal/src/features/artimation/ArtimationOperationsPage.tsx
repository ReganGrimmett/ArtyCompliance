import { useCallback, useState } from 'react'
import ArtimationInfrastructurePanel from './ArtimationInfrastructurePanel'
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Card, CardContent, FormControlLabel, MenuItem, Stack, Switch, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { canEditAutomation } from '../../services/api/artimationAutomationAuthoring'
import { readEvidenceGovernanceSettings, readOperationalSettings, readWorkspaceRunners, updateEvidenceGovernanceSettings } from '../../services/api/artimationOperations'
import type { EvidenceGovernanceSettings } from '../../services/api/artimationOperations'
import { artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { friendlyRunnerLabel } from './artimationDisplayLabels'
export default function ArtimationRunnersPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !canAuthorArtimation(session.context, P.artimationRunnerAdmin)) return <Alert severity="info">Runner inventory requires direct Target membership and Runner administration permission.</Alert>
  return <Runners key={stamp} />
}
function Runners() {
  const session = useArtySession(); const canAudit = Boolean(session.context?.permissions.includes(P.artimationAuditView))
  const [skip, setSkip] = useState(0); const [type, setType] = useState(''); const [enabled, setEnabled] = useState('all')
  const loader = useCallback((target: string, signal: AbortSignal) => readWorkspaceRunners(target, signal, skip, type, enabled === 'all' ? undefined : enabled === 'enabled'), [skip, type, enabled]); const read = useArtimationRead(loader, true)
  return <Stack spacing={2}><Typography variant="h6">Runners</Typography><ArtimationInfrastructurePanel onChanged={read.reload} /><Typography color="text.secondary">ARTY-managed collection capacity for this organization. A recent check-in confirms recorded runner state; collection admission still verifies live availability.</Typography>
    <Stack component="form" direction={{ xs: 'column', md: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); read.reload() }}>
      <TextField select fullWidth label="Collection method" value={type} onChange={event => { setSkip(0); setType(event.target.value) }}><MenuItem value="">All collection methods</MenuItem><MenuItem value="Web">Secure browser</MenuItem><MenuItem value="Windows">Managed script</MenuItem></TextField>
      <TextField select label="Registration status" value={enabled} onChange={event => { setSkip(0); setEnabled(event.target.value) }} sx={{ minWidth: 200 }}><MenuItem value="all">All registrations</MenuItem><MenuItem value="enabled">Enabled</MenuItem><MenuItem value="disabled">Disabled</MenuItem></TextField>
      <Button type="submit">Apply filter</Button><Button onClick={read.reload}>Refresh Runners</Button>
    </Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No Runners match the current organization and filters.</Alert>}
    {read.data?.items.map(item => <Card key={item.runnerInstanceId} variant="outlined"><CardContent><Stack spacing={1}>
      <Typography variant="h6">{friendlyRunnerLabel(item.runnerType)}</Typography>
      <Typography color="text.secondary">{item.scopeType === 'Provider' ? 'Managed by an authorized provider' : 'Managed for this organization'}</Typography>
      <Typography>Registration: {item.isEnabled ? 'Enabled' : 'Disabled'}</Typography>
      <Typography>Workload sign-in: {item.workloadEnrolled ? 'Ready' : 'Setup required'}</Typography>
      <Typography>Last check-in: {new Date(item.lastHeartbeatAtUtc).toLocaleString()}</Typography>
      <Typography>Concurrent collection limit: {item.maxConcurrentJobs}</Typography>
      {canAudit && <Accordion disableGutters elevation={0} sx={{ border: 1, borderColor: 'divider', '&::before': { display: 'none' } }}>
        <AccordionSummary><Typography sx={{ fontWeight: 700 }}>Technical runner details</Typography></AccordionSummary>
        <AccordionDetails><Stack spacing={0.75}><Typography sx={{ overflowWrap: 'anywhere' }}>Runner identifier: {item.runnerInstanceId}</Typography><Typography>Application version: {item.applicationVersion || 'Not reported'}</Typography><Typography>Protocol version: {item.protocolVersion}</Typography></Stack></AccordionDetails>
      </Accordion>}
    </Stack></CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous Runners</Button><Typography>{read.data.totalCount} registered Runners</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next Runners</Button></Stack>}
  </Stack>
}
export function ArtimationSettingsPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !canEditAutomation(session.context)) return <Alert severity="info">Operational Settings require Automation editing and Artifact definition management permissions.</Alert>
  return <Settings key={stamp} />
}
function Settings() {
  const session = useArtySession(); const canAudit = Boolean(session.context?.permissions.includes(P.artimationAuditView))
  const read = useArtimationRead(readOperationalSettings, true); const policy = (value: boolean | null) => value === null ? 'Not configured' : value ? 'Required' : 'Optional'
  const risk = (value: string) => ({ ReadOnly: 'Read-only', Low: 'Low risk', Medium: 'Moderate risk', High: 'High risk' } as Record<string, string>)[value] ?? 'Administrator reviewed'
  return <Stack spacing={2}><Stack direction="row" sx={{ justifyContent: 'space-between' }}><Typography variant="h6">Artimation Settings</Typography><Button onClick={read.reload}>Refresh Settings</Button></Stack><AuthoringReadState {...read} />
    <EvidenceReleaseSettings />
    {read.data && <>
      <Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="h6">Artifact collection scope</Typography><Typography color="text.secondary">These organization rules determine which configured Artifact technologies and service agreements must match before collection.</Typography><Typography>Scope policy: {read.data.hasConfiguredApplicabilityPolicy ? 'Configured for this organization' : 'Uses standard Artifact applicability'}</Typography><Typography>Technology match: {policy(read.data.requireTechnologyAssociations)}</Typography><Typography>Service agreement match: {policy(read.data.requireServiceAgreementAssociations)}</Typography></Stack></CardContent></Card>
      {canAudit && <Accordion disableGutters elevation={0} sx={{ border: 1, borderColor: 'divider', '&::before': { display: 'none' } }}>
        <AccordionSummary><Typography variant="h6">Technical runtime details</Typography></AccordionSummary>
        <AccordionDetails><Stack spacing={1}><Typography>Protocol version: {read.data.protocolVersion}</Typography><Typography>Schedule check interval: {read.data.scheduleSweepIntervalSeconds} seconds</Typography><Typography>Schedule candidate timeout: {read.data.scheduleCandidateTimeoutSeconds} seconds</Typography></Stack></AccordionDetails>
      </Accordion>}
      <Typography variant="h6">Available collection actions</Typography>
      <Typography color="text.secondary">Actions approved by ARTY for use in published collection workflows.</Typography>
      {read.data.actions.map(action => <Card key={action.actionType + ':' + action.version} variant="outlined"><CardContent><Stack spacing={1}>
        <Typography variant="subtitle1">{action.label}</Typography>
        <Typography>Collection method: {action.supportedRunnerTypes.map(friendlyRunnerLabel).join(', ')}</Typography>
        <Typography>Risk level: {risk(action.riskClassification)}</Typography>
        <Typography>Workflow publishing: {action.enabledForPublication ? 'Available' : 'Unavailable'}{action.availabilityReason ? ' · ' + action.availabilityReason : ''}</Typography>
        {canAudit && <Accordion disableGutters elevation={0} sx={{ border: 1, borderColor: 'divider', '&::before': { display: 'none' } }}>
          <AccordionSummary><Typography sx={{ fontWeight: 700 }}>Technical action details</Typography></AccordionSummary>
          <AccordionDetails><Stack spacing={0.75}><Typography>Category: {action.category}</Typography><Typography>Action version: {action.version}</Typography>{action.requiredPermission && <Typography sx={{ overflowWrap: 'anywhere' }}>Required permission: {action.requiredPermission}</Typography>}</Stack></AccordionDetails>
        </Accordion>}
      </Stack></CardContent></Card>)}
    </>}
  </Stack>
}
function EvidenceReleaseSettings() {
  const session = useArtySession(); const target = session.context?.targetOrganizationId
  const canManage = Boolean(session.context?.permissions.includes(P.artifactGovernanceManage))
  const read = useArtimationRead(readEvidenceGovernanceSettings, true)
  return <Card variant="outlined"><CardContent><Stack spacing={1.5}>
    <Typography variant="h6">Evidence release after collection</Typography>
    <Typography color="text.secondary">Choose when official Artimation collection results become available to the Artifact and its Assessment.</Typography>
    <AuthoringReadState {...read} />
    {read.data && target && <EvidenceReleaseForm key={read.data.concurrencyToken ?? 'default'} settings={read.data} target={target} canManage={canManage} reload={read.reload} />}
  </Stack></CardContent></Card>
}
function EvidenceReleaseForm({ settings, target, canManage, reload }: { settings: EvidenceGovernanceSettings; target: string; canManage: boolean; reload: () => void }) {
  const [hold, setHold] = useState(settings.holdArtimationEvidenceForSecurityClearance); const [saving, setSaving] = useState(false); const [error, setError] = useState('')
  const changed = hold !== settings.holdArtimationEvidenceForSecurityClearance
  const save = async () => {
    if (!canManage || !changed) return
    setSaving(true); setError('')
    try {
      await updateEvidenceGovernanceSettings(target, { requireArtifactQaApproval: settings.requireArtifactQaApproval,
        holdArtimationEvidenceForSecurityClearance: hold, defaultRetentionDays: settings.defaultRetentionDays,
        expectedConcurrencyToken: settings.concurrencyToken })
      reload()
    } catch { setError('The evidence release setting changed or could not be saved. Refresh and try again.') }
    finally { setSaving(false) }
  }
  return <>
    <FormControlLabel control={<Switch checked={hold} disabled={!canManage || saving} onChange={event => setHold(event.target.checked)} />}
      label="Hold collected evidence until security clearance" />
    <Alert severity={hold ? 'info' : 'warning'}>{hold
      ? 'Collected evidence remains in quarantine until its security scan is clean.'
      : 'Collected evidence is available immediately. Security scanning continues in the background and ARTY rejects the evidence if a threat is detected.'}</Alert>
    {!canManage && <Typography color="text.secondary">Evidence governance permission is required to change this setting.</Typography>}
    {error && <Alert severity="error">{error}</Alert>}
    {canManage && <Stack direction="row" spacing={1}><Button variant="contained" disabled={!changed || saving} onClick={() => void save()}>{saving ? 'Saving…' : 'Save release setting'}</Button>
      {changed && <Button disabled={saving} onClick={() => setHold(settings.holdArtimationEvidenceForSecurityClearance)}>Cancel</Button>}</Stack>}
    <Typography variant="body2" color="text.secondary">This setting applies to future official collections. Test Runs remain isolated previews and never add evidence to an Assessment.</Typography>
  </>
}
