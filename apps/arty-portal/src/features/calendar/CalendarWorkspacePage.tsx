import { useEffect, useState } from 'react'
import {
  Alert, Box, Button, Chip, LinearProgress, MenuItem, Paper, Stack,
  Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { hasPermission } from '../../auth/permissions'
import {
  getArtimationCalendarPage, getOperatingCalendarPage,
  type ArtimationCalendarKind, type ArtimationCalendarEntry, type OperatingCalendarEntry,
} from '../../services/api/calendar'

type CalendarRow = {
  key: string; name: string; atUtc: string; status: string; configuration?: string
  runState?: string | null; throughUtc?: string | null; diagnosticCode?: string | null; nextAttemptAtUtc?: string | null
}
type LoadedPage = { requestKey: string; rows: CalendarRow[]; hasMore: boolean; next?: string; nextSkip: number }
const formatUtc = (value: string) => new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium', timeStyle: 'short', timeZone: 'UTC',
}).format(new Date(value)) + ' UTC'
const operatingRow = (value: OperatingCalendarEntry): CalendarRow => ({
  key: value.id, name: value.title, atUtc: value.atUtc, status: value.status,
})
const artimationRow = (value: ArtimationCalendarEntry): CalendarRow => ({
  key: value.key, name: value.name, atUtc: value.atUtc, status: value.status,
  configuration: value.configurationStatus, runState: value.runState, throughUtc: value.throughUtc,
  diagnosticCode: value.diagnosticCode, nextAttemptAtUtc: value.nextAttemptAtUtc,
})

export default function CalendarWorkspacePage() {
  const { context, workspaceSessionKey } = useArtySession()
  const [view, setView] = useState<'Operating' | ArtimationCalendarKind>('Operating')
  const [from, setFrom] = useState(() => new Date().toISOString().slice(0, 10))
  const [to, setTo] = useState(() => new Date(Date.now() + 30 * 86400000).toISOString().slice(0, 10))
  const [reload, setReload] = useState(0)
  const [navigation, setNavigation] = useState<{ filterKey: string; next?: string; skip: number }>()
  const [loaded, setLoaded] = useState<LoadedPage>()
  const [error, setError] = useState<{ requestKey: string; message: string }>()
  const target = context?.targetOrganizationId
  const canRead = hasPermission(context?.permissions, 'calendar.view')
  const canReadArtimation = canRead && hasPermission(context?.permissions, 'artimation.automation.view')
  const effectiveView = canReadArtimation ? view : 'Operating'
  const fromUtc = `${from}T00:00:00.000Z`
  const toUtc = `${to}T00:00:00.000Z`
  const interval = Date.parse(toUtc) - Date.parse(fromUtc)
  const validRange = Number.isFinite(interval) && interval > 0 && interval <= 90 * 86400000
  const scopeKey = [workspaceSessionKey, target, context?.actorOrganizationId, context?.accessGrantId,
    context?.permissions.join('|')].join(':')
  const filterKey = [scopeKey, effectiveView, from, to].join(':')
  const next = navigation?.filterKey === filterKey ? navigation.next : undefined
  const skip = navigation?.filterKey === filterKey ? navigation.skip : 0
  const requestKey = [filterKey, next, skip, reload].join(':')
  // Hide a prior organization/query synchronously, before effect cleanup or any new response.
  const page = loaded?.requestKey === requestKey ? loaded : undefined
  const message = error?.requestKey === requestKey ? error.message : undefined

  useEffect(() => {
    if (!target || !canRead || !validRange) return
    const controller = new AbortController()
    let current = true
    const request = effectiveView === 'Operating'
      ? getOperatingCalendarPage(target, fromUtc, toUtc, skip, controller.signal).then(result => ({
        rows: result.items.map(operatingRow), hasMore: result.skip + result.items.length < result.total,
        nextSkip: result.skip + result.items.length,
      }))
      : getArtimationCalendarPage(target, fromUtc, toUtc, effectiveView, next, controller.signal).then(result => ({
        rows: result.items.map(artimationRow), hasMore: result.hasMore,
        next: result.continuation ?? undefined, nextSkip: 0,
      }))
    request.then(result => {
      if (current) { setLoaded({ requestKey, ...result }); setError(undefined) }
    }).catch(() => {
      if (current && !controller.signal.aborted) setError({ requestKey, message: 'Unable to load this calendar view. Try again or check your access.' })
    })
    return () => { current = false; controller.abort() }
  }, [target, canRead, validRange, effectiveView, fromUtc, toUtc, skip, next, requestKey])

  if (!target) return <Alert severity="info">Select an organization to view its calendar.</Alert>
  if (!canRead) return <Alert severity="info">Calendar access is not available in this workspace.</Alert>
  return <Stack spacing={2.5} sx={{ minWidth: 0 }}>
    <Box>
      <Typography variant="h4">Calendar</Typography>
      <Typography color="text.secondary">Assessment activities and governed collection schedules for {context?.targetOrganizationName}.</Typography>
    </Box>
    <Paper variant="outlined" sx={{ p: 2.5 }}>
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
        <TextField select label="Calendar view" value={effectiveView} onChange={event => setView(event.target.value as typeof view)} sx={{ minWidth: 230 }}>
          <MenuItem value="Operating">Operating calendar</MenuItem>
          {canReadArtimation && <MenuItem value="Planned">Planned collections</MenuItem>}
          {canReadArtimation && <MenuItem value="Occurrences">Collection occurrences</MenuItem>}
          {canReadArtimation && <MenuItem value="Observations">Scheduling observations</MenuItem>}
        </TextField>
        <TextField label="From (UTC)" type="date" value={from} onChange={event => setFrom(event.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
        <TextField label="Until (UTC, exclusive)" type="date" value={to} onChange={event => setTo(event.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
      </Stack>
    </Paper>
    {!validRange && <Alert severity="warning">Choose an end date after the start date, within 90 days.</Alert>}
    {effectiveView === 'Planned' && <Alert severity="info">Planned collections are recurrence previews. Admission still depends on current authority, publication, capacity and runner availability.</Alert>}
    {message && <Alert severity="error" action={<Button color="inherit" onClick={() => setReload(value => value + 1)}>Retry</Button>}>{message}</Alert>}
    {validRange && !message && !page && <LinearProgress aria-label="Loading calendar" />}
    {validRange && page && <>
      {page.rows.length === 0 ? <Alert severity="info">No visible entries in this page and date range.</Alert> :
        <TableContainer component={Paper} variant="outlined" sx={{ maxWidth: '100%' }}>
          <Table aria-label="Calendar entries" sx={{ minWidth: 650 }}>
            <TableHead><TableRow><TableCell>Activity</TableCell><TableCell>Time</TableCell><TableCell>Status</TableCell><TableCell>Details</TableCell></TableRow></TableHead>
            <TableBody>{page.rows.map(row => <TableRow key={row.key}>
              <TableCell><Typography sx={{ fontWeight: 600 }}>{row.name}</Typography></TableCell>
              <TableCell>{formatUtc(row.atUtc)}{row.throughUtc && <Typography variant="body2" color="text.secondary">Range through {formatUtc(row.throughUtc)}</Typography>}</TableCell>
              <TableCell><Chip label={row.status} size="small" variant="outlined" /></TableCell>
              <TableCell>{row.configuration && <Typography variant="body2">Configuration: {row.configuration}</Typography>}
                {row.runState && <Typography variant="body2">Run: {row.runState}</Typography>}
                {row.nextAttemptAtUtc && <Typography variant="body2">Next attempt: {formatUtc(row.nextAttemptAtUtc)}</Typography>}
                {row.diagnosticCode && <Typography variant="body2">{row.diagnosticCode}</Typography>}
              </TableCell>
            </TableRow>)}</TableBody>
          </Table>
        </TableContainer>}
      <Stack direction="row" spacing={2} sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography color="text.secondary">Showing {page.rows.length} visible entries</Typography>
        <Stack direction="row" spacing={1}>
          {(next || skip > 0) && <Button onClick={() => setNavigation({ filterKey, skip: 0 })}>First page</Button>}
          <Button variant="outlined" disabled={!page.hasMore} onClick={() => setNavigation({ filterKey, next: page.next, skip: page.nextSkip })}>Next page</Button>
        </Stack>
      </Stack>
    </>}
  </Stack>
}
