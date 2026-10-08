import { Alert, Box, Button, Card, CardContent, Chip, Stack, Typography } from '@mui/material'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import LinkRoundedIcon from '@mui/icons-material/LinkRounded'
import CalendarMonthRoundedIcon from '@mui/icons-material/CalendarMonthRounded'
import ShieldOutlinedIcon from '@mui/icons-material/ShieldOutlined'
import PlayCircleOutlineRoundedIcon from '@mui/icons-material/PlayCircleOutlineRounded'
import ScheduleRoundedIcon from '@mui/icons-material/ScheduleRounded'
import StorageRoundedIcon from '@mui/icons-material/StorageRounded'
import EditOutlinedIcon from '@mui/icons-material/EditOutlined'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import type { OrganizationArtifactDetail } from '../../services/api/organizationArtifacts'
import type { Schedule } from '../../services/api/artimationSchedules'
import type { ArtifactRuntimeRead } from './ArtifactAutomationRunHistory'
import ArtimationCollectAction from './ArtimationCollectAction'
import ArtifactTestRunAction from './ArtifactTestRunAction'
const time = (value: string | null | undefined) => value ? new Date(value).toLocaleString() : 'Not recorded'
function StatusCard({ icon, title, value, children, onClick }: { icon: React.ReactNode; title: string; value: string; children: React.ReactNode; onClick?: () => void }) {
  return <Card variant="outlined" sx={{ minWidth: 0, borderRadius: '10px', boxShadow: 'none' }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack direction="row" spacing={1.5}>
    <Box sx={{ p: 1, borderRadius: '8px', bgcolor: 'action.hover', color: 'primary.main', display: 'flex', height: 'fit-content' }}>{icon}</Box>
    <Box sx={{ flex: 1, minWidth: 0, overflowWrap: 'anywhere' }}><Typography variant="subtitle2" sx={{ fontWeight: 750 }}>{title}</Typography><Typography variant="body2" sx={{ fontWeight: 650, mt: .5 }}>{value}</Typography>{children}</Box>
    {onClick && <Button onClick={onClick} aria-label={`Open ${title} settings`} sx={{ minWidth: 28, p: .5 }}>›</Button>}
  </Stack></CardContent></Card>
}
export default function ArtifactAutomationDashboard({ detail, runtime, schedules, editable, configure, connections, scheduleSettings }: {
  detail: OrganizationArtifactDetail; runtime: ArtifactRuntimeRead; schedules: { data: { totalCount: number; items: Schedule[] } | null; error: boolean; loading: boolean };
  editable: boolean; configure: (step: number) => void; connections: () => void; scheduleSettings: () => void;
}) {
  const session = useArtySession(); const artifact = detail.artifact; const permissions = session.context!.permissions
  const verified = Boolean(runtime.data && !runtime.error); const data = runtime.data
  const active = verified && !artifact.isArchived && !artifact.isDeleted && Boolean(artifact.artifactDefinitionId && artifact.artifactDefinitionVersionId && detail.configuration?.artimationVersionId)
  const running = active && data!.activeRunCount > 0
  const successful = data?.lastSuccessfulRun; const evidence = data?.latestEvidence
  const evidenceAllowed = permissions.includes(P.artimationEvidenceView)
  const scheduleValue = schedules.error ? 'Unable to verify' : schedules.loading ? 'Verifying' : schedules.data?.totalCount ? `${schedules.data.totalCount} configured` : 'Not configured'
  if (session.context!.targetOrganizationId !== artifact.ownerOrganizationId || data && data.artifactId !== artifact.artifactId) return <Alert severity="info">Verifying Artifact dashboard context</Alert>
  return <Card variant="outlined" sx={{ borderRadius: '12px', minWidth: 0, boxShadow: 'none', '& .MuiButton-outlined:not(.Mui-disabled)': { color: 'primary.dark' } }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack spacing={1.25}>
    <Alert severity={runtime.error ? 'warning' : active ? 'success' : 'info'} sx={{ alignItems: 'center', '& .MuiAlert-message': { flex: 1 } }} action={<Chip size="small" variant="outlined" label={runtime.error ? 'Unverified' : runtime.loading ? 'Verifying' : active ? 'Active' : 'Inactive'} />}>
      <Typography variant="h6" sx={{ fontWeight: 800 }}>{artifact.isArchived ? 'Archived Automation' : runtime.error ? 'Automation state unavailable' : active ? 'Automation Active' : 'Automation Inactive'}</Typography>
      <Typography variant="body2">{artifact.isArchived ? 'This Artifact is archived. Historical configuration and execution remain available; new collection is disabled.' : runtime.error ? 'Showing the last verified snapshot. Refresh before operating.' : runtime.loading ? 'Verifying current execution and Schedule state.' : active ? running ? `${data!.activeRunCount} active execution(s) · ${data!.activeScheduleCount ?? 0} active Schedule(s). Evidence acceptance remains governed separately.` : `The published automation is ready. ${data!.activeScheduleCount ?? 0} active Schedule(s); no collection is currently running.` : 'This Artifact does not have an active published automation binding.'}</Typography>
    </Alert>
    <Box sx={{ display: 'grid', gap: 1.25, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2,minmax(0,1fr))', lg: 'repeat(4,minmax(0,1fr))' } }}>
      <StatusCard icon={<DescriptionOutlinedIcon />} title="Recipe Binding" value="Configured" onClick={() => configure(3)}><Typography variant="body2" color="text.secondary">Immutable published version</Typography><Typography variant="caption" color="text.secondary">{detail.configuration?.artimationVersionId}</Typography></StatusCard>
      <StatusCard icon={<LinkRoundedIcon />} title="Authentication Source" value={detail.configuration?.integrationConnectionId ? 'Saved default' : 'Automatic resolution'} onClick={permissions.includes(P.artimationConnectionView) ? connections : undefined}><Typography variant="body2" color="text.secondary">ARTY uses this saved sign-in context for collection. Artifacts that share it can continue after one verified sign-in.</Typography></StatusCard>
      <StatusCard icon={<CalendarMonthRoundedIcon />} title="Schedule" value={scheduleValue} onClick={scheduleSettings}><Typography variant="body2" color="text.secondary">{data?.activeScheduleCount === undefined ? 'Current activation state not verified' : `${data.activeScheduleCount} active Schedule(s)`}</Typography></StatusCard>
      <StatusCard icon={<ShieldOutlinedIcon />} title="Validation Policy" value="Recipe governed" onClick={() => configure(2)}><Typography variant="body2" color="text.secondary">Published Recipe validation and authoritative evidence policy</Typography></StatusCard>
    </Box>
    <Box sx={{ display: 'grid', gap: 1.25, gridTemplateColumns: { xs: '1fr', md: 'repeat(3,minmax(0,1fr))' } }}>
      <StatusCard icon={<PlayCircleOutlineRoundedIcon />} title="Last Successful Run" value={successful ? 'Technical success' : data?.lastSuccessfulRun === null ? 'Not run successfully yet' : 'Not verified'}><Typography variant="body2" color="text.secondary">{successful ? time(successful.completedAtUtc) : 'Successful execution does not establish accepted evidence.'}</Typography>{successful && <Typography variant="caption" color="text.secondary">{successful.executionId}</Typography>}</StatusCard>
      <StatusCard icon={<ScheduleRoundedIcon />} title="Next Scheduled Run" value={data?.nextSchedule ? 'Scheduled' : data?.nextSchedule === null ? 'No pending dispatch occurrence' : 'Not verified'} onClick={scheduleSettings}>{data?.nextSchedule && <><Typography variant="body2" color="text.secondary">{time(data.nextSchedule.scheduledForUtc)}</Typography><Typography variant="body2" color="text.secondary">{data.nextSchedule.name} · {data.nextSchedule.timeZoneId}</Typography></>}</StatusCard>
      <StatusCard icon={<StorageRoundedIcon />} title="Evidence Freshness" value={!evidenceAllowed ? 'Evidence permission required' : evidence ? `${evidence.storageState} · ${evidence.lifecycleState}` : data?.latestEvidence === null ? 'No collection version yet' : 'Not verified'}>
        {evidenceAllowed && evidence ? <><Typography variant="body2" color="text.secondary">Collected: {time(evidence.collectedAtUtc)}</Typography>{evidence.freshUntilUtc && <Typography variant="body2" color="text.secondary">Fresh until: {time(evidence.freshUntilUtc)}</Typography>}{evidence.expiresAtUtc && <Typography variant="body2" color="text.secondary">Expires: {time(evidence.expiresAtUtc)}</Typography>}<Button component={Link} to={`/artifacts/${encodeURIComponent(artifact.artifactId)}?tab=versions&versionId=${encodeURIComponent(evidence.artifactVersionId)}`}>View evidence version {evidence.versionNumber}</Button></> : <Typography variant="body2" color="text.secondary">Evidence is never declared accepted by technical execution success.</Typography>}
      </StatusCard>
    </Box>
    <Stack direction={{ xs: 'column', sm: 'row' }} useFlexGap sx={{ flexWrap: 'wrap', gap: 1, '& > *': { flex: { sm: '1 1 150px' } } }}>
      {artifact.artifactDefinitionId && artifact.artifactDefinitionVersionId && <ArtimationCollectAction artifactId={artifact.artifactId} definitionId={artifact.artifactDefinitionId} versionId={artifact.artifactDefinitionVersionId} expectedTargetOrganizationId={artifact.ownerOrganizationId} label="Run Now" disabled={artifact.isArchived || artifact.isDeleted} onAdmitted={runtime.reload} />}
      <ArtifactTestRunAction artifactId={artifact.artifactId} target={artifact.ownerOrganizationId} disabled={artifact.isArchived || artifact.isDeleted} onQueued={() => configure(2)} />
      <Button variant="outlined" startIcon={<EditOutlinedIcon />} onClick={() => configure(0)}>{editable ? 'Edit Configuration' : 'View Configuration'}</Button>
      <Button variant="outlined" onClick={scheduleSettings}>Manage Schedule</Button>
      <Button variant="outlined" onClick={() => document.getElementById('artifact-automation-run-history')?.scrollIntoView({ behavior: 'smooth', block: 'start' })}>View Run History</Button>
    </Stack>
  </Stack></CardContent></Card>
}