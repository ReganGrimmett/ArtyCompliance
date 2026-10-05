import { Alert, Box, Button, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { readArtimationOverview } from '../../services/api/artimationWorkspace'
import { canReadArtimationOverview } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'

export default function ArtimationWorkspacePage() {
  const session = useArtySession()
  const read = useArtimationRead(readArtimationOverview, canReadArtimationOverview(session.context?.permissions))
  if (session.busy || session.initializing || read.loading) return <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }} role="status"><CircularProgress size={24} />Loading Artimation overview</Stack>
  if (read.error) return <Alert severity="error" action={<Button onClick={read.reload}>Retry</Button>}>The current workspace overview could not be verified.</Alert>
  if (!read.data) return null
  const data = read.data
  const metrics: [string, number | null][] = [['Artifact automations', data.automationCount], ['Runs', data.runCount],
    ['Active runs', data.activeRunCount], ['Connections', data.connectionCount], ['Schedules', data.scheduleCount], ['Evidence', data.evidenceCount]]
  return <Stack spacing={3}>
    <Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
      <Typography variant="h6">Overview</Typography><Button onClick={read.reload}>Refresh overview</Button>
    </Stack>
    <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', xl: 'repeat(3, minmax(0, 1fr))' } }}>
      {metrics.filter(([, value]) => value !== null).map(([label, value]) => <Card key={label} variant="outlined">
        <CardContent><Typography color="text.secondary">{label}</Typography><Typography variant="h4" sx={{ mt: 1 }}>{value}</Typography></CardContent>
      </Card>)}
    </Box>
    {data.automationCount === 0 && <Alert severity="info">No published Artifact automations are available in this workspace.</Alert>}
    <Typography variant="body2" color="text.secondary">Verified at {new Date(data.asOfUtc).toLocaleString()}</Typography>
  </Stack>
}