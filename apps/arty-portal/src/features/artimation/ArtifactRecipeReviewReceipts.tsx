import { useCallback } from 'react'
import { Alert, Box, Button, Card, CardContent, Stack, Typography } from '@mui/material'
import EditRoundedIcon from '@mui/icons-material/EditRounded'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readSchedules } from '../../services/api/artimationSchedules'
import { readRecipeTests, type RecipeTestRun } from '../../services/api/artimationRecipeTests'
import { useArtimationRead } from './useArtimationRead'
import { friendlyTestModeLabel } from './artimationDisplayLabels'
const activeTests = (runs: RecipeTestRun[]) => runs.some(run => ['Queued', 'Running'].includes(run.state))
function scheduleDescription(rule: string | null | undefined) {
  if (!rule) return 'One-time collection'
  if (/FREQ=DAILY/i.test(rule)) return 'Daily collection'
  if (/FREQ=WEEKLY/i.test(rule)) return 'Weekly collection'
  if (/FREQ=MONTHLY/i.test(rule)) return 'Monthly collection'
  return 'Custom saved schedule'
}
function ReceiptCard({ title, onEdit, children }: { title: string; onEdit: () => void; children: React.ReactNode }) {
  return <Card variant="outlined" sx={{ borderRadius: '12px', minWidth: 0, boxShadow: 'none' }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack spacing={1.5}>
    <Box sx={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: 1 }}><Typography variant="h6" sx={{ fontWeight: 800, fontSize: 18 }}>{title}</Typography><Button size="small" sx={{ flexShrink: 0, color: 'primary.dark' }} startIcon={<EditRoundedIcon />} onClick={onEdit}>Edit</Button></Box>{children}
  </Stack></CardContent></Card>
}
export default function ArtifactRecipeReviewReceipts({ artifactId, recipeId, onEdit }: { artifactId: string; recipeId: string; onEdit: () => void }) {
  const session = useArtySession()
  const canView = Boolean(session.context?.permissions.includes(P.artimationAutomationView))
  const canViewArtifact = Boolean(session.context?.permissions.includes(P.artifactView))
  const scheduleLoader = useCallback((target: string, signal: AbortSignal) => readSchedules(target, signal, 0, '', '', artifactId), [artifactId])
  const testLoader = useCallback((target: string, signal: AbortSignal) => readRecipeTests(target, recipeId, signal), [recipeId])
  const schedules = useArtimationRead(scheduleLoader, canView && canViewArtifact, artifactId)
  const tests = useArtimationRead(testLoader, canView, recipeId, { intervalMs: 5000, while: activeTests })
  const latest = tests.data?.reduce<RecipeTestRun | null>((current, run) => !current || Date.parse(run.createdAtUtc) > Date.parse(current.createdAtUtc) ? run : current, null)
  return <>
    <ReceiptCard title="Schedule" onEdit={onEdit}>
      {!canView || !canViewArtifact ? <Typography variant="body2">Schedule viewing permission required</Typography> : schedules.loading ? <Typography variant="body2" role="status">Loading Artifact Schedules</Typography> : schedules.error ? <Alert severity="warning">Schedule status unavailable. Reload before relying on this summary.</Alert> : <>
        <Typography variant="body2">{schedules.data?.totalCount === 0 ? 'Not scheduled (manual execution only)' : `${schedules.data?.totalCount} governed Artifact Schedules`}</Typography>
        {schedules.data?.items.slice(0, 2).map(schedule => <Box key={schedule.id}><Typography variant="body2" sx={{ fontWeight: 650, overflowWrap: 'anywhere' }}>{schedule.version.name} · {schedule.status}</Typography><Typography variant="body2" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>{scheduleDescription(schedule.version.recurrence.recurrenceRule)} · {schedule.version.recurrence.timeZoneId}</Typography></Box>)}
        {Boolean(schedules.data && schedules.data.totalCount > 2) && <Button size="small" onClick={onEdit}>View all Artifact Schedules</Button>}
      </>}
      <Typography variant="body2" color="text.secondary">ARTY saves the exact automation settings used by each schedule.</Typography>
    </ReceiptCard>
    <ReceiptCard title="Last Test Run" onEdit={onEdit}>
      {!canView ? <Typography variant="body2">Automation viewing permission is required</Typography> : tests.loading ? <Typography variant="body2" role="status">Loading recent test runs</Typography> : tests.error ? <Alert severity="warning">Test result unavailable. Reload before relying on this summary.</Alert> : latest ? <>
        <Typography variant="body2" sx={{ fontWeight: 750 }}>{friendlyTestModeLabel(latest.mode)} · {latest.state}</Typography>
        <Typography variant="body2">Requested: {new Date(latest.createdAtUtc).toLocaleString()}</Typography>
        {latest.completedAtUtc && <Typography variant="body2">Completed: {new Date(latest.completedAtUtc).toLocaleString()}</Typography>}
        {latest.failureCode && <Typography variant="body2">The latest test needs attention. Open its details to review the failed step.</Typography>}
        {latest.cancellationRequested && <Typography variant="body2">Cancellation requested</Typography>}
        <Button size="small" sx={{ color: 'primary.dark' }} onClick={onEdit}>View Test Run Details</Button>
      </> : <Typography variant="body2">Not run yet</Typography>}
      <Typography variant="body2" color="text.secondary">Test runs do not create compliance evidence.</Typography>
    </ReceiptCard>
  </>
}
