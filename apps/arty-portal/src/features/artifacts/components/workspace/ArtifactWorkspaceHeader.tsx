import { Box, Button, Chip, Stack, Typography } from '@mui/material'
import TrackChangesRoundedIcon from '@mui/icons-material/TrackChangesRounded'
import BarChartRoundedIcon from '@mui/icons-material/BarChartRounded'
import ChevronRightRoundedIcon from '@mui/icons-material/ChevronRightRounded'
import type { OrganizationArtifactLibraryItem } from '../../../../services/api/organizationArtifacts'
import type { ArtifactWorkspaceTab } from '../../models/artifactWorkspaceRouteModel'
import { resolveArtifactLifecyclePresentation } from './ArtifactInventoryLifecyclePresentation'

type Props = { artifact: OrganizationArtifactLibraryItem; onNavigateTab?: (tab: ArtifactWorkspaceTab) => void }
function formatTimestamp(value: string | null | undefined) {
  if (!value) return 'Not available'
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? 'Not available' : new Intl.DateTimeFormat(undefined, { year: 'numeric', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' }).format(date)
}
function SummaryItem({ label, value }: { label: string; value: string }) {
  return <Box sx={{ minWidth: 0 }}><Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: .35 }}>{label}</Typography><Typography variant="body2" title={value} sx={{ fontWeight: 750, overflowWrap: 'anywhere' }}>{value}</Typography></Box>
}
export default function ArtifactWorkspaceHeader({ artifact, onNavigateTab }: Props) {
  const lifecycle = resolveArtifactLifecyclePresentation(artifact.status, artifact.isArchived, artifact.isDeleted)
  return <Stack spacing={1}>
    <Stack direction="row" spacing={2} sx={{ justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: { xs: 'wrap', sm: 'nowrap' }, rowGap: 1 }}>
      <Box sx={{ minWidth: 0 }}><Stack direction="row" spacing={1.5} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
        <Typography variant="h4" sx={{ fontWeight: 850, lineHeight: 1.15, fontSize: { xs: '1.5rem', md: '1.8rem' }, overflowWrap: 'anywhere' }}>{artifact.name}</Typography>
        <Chip size="small" color={lifecycle.color} variant={lifecycle.variant} label={lifecycle.label} aria-label={`Artifact lifecycle: ${lifecycle.label}`} />
      </Stack><Typography variant="body2" color="text.secondary" sx={{ mt: .5 }}>Organization Artifact</Typography></Box>
      <Stack direction="row" spacing={.75}><Chip size="small" variant="outlined" sx={{ borderRadius: '6px' }} label={artifact.artifactType || 'Artifact'} /><Chip size="small" variant="outlined" sx={{ borderRadius: '6px' }} label={artifact.collectionMethod || 'Not specified'} /></Stack>
    </Stack>
    <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2,minmax(0,1fr))', md: 'repeat(4,minmax(0,1fr))', lg: 'repeat(4,minmax(0,1fr)) minmax(175px,1.1fr) minmax(175px,1.1fr)' }, gap: 1.5, pt: 1.25, borderTop: 1, borderColor: 'divider', alignItems: 'center' }}>
      <SummaryItem label="Type" value={artifact.artifactType || 'Artifact'} />
      <SummaryItem label="Framework" value={artifact.frameworkName ?? 'Not mapped'} />
      <SummaryItem label="Collection Type" value={artifact.collectionMethod || 'Not specified'} />
      <SummaryItem label="Last Updated" value={formatTimestamp(artifact.updatedAtUtc ?? artifact.createdAtUtc)} />
      {[{ label: 'Objective Mappings', count: artifact.objectiveMappingCount, tab: 'control-mappings' as const, icon: <TrackChangesRoundedIcon /> }, { label: 'Assessments Using', count: artifact.assessmentUseCount, tab: 'assessments-using' as const, icon: <BarChartRoundedIcon /> }].map(metric => <Button key={metric.tab} variant="outlined" disabled={!onNavigateTab} onClick={() => onNavigateTab?.(metric.tab)} startIcon={metric.icon} endIcon={<ChevronRightRoundedIcon />} sx={{ borderRadius: '8px', minWidth: 0, justifyContent: 'space-between', bgcolor: 'action.hover', px: 1.5, py: .75, textTransform: 'none', '& .MuiButton-startIcon': { mr: 1 }, '& .MuiButton-startIcon svg': { fontSize: 26 } }}>
        <Box sx={{ textAlign: 'left', minWidth: 0 }}><Typography variant="caption" sx={{ display: 'block', whiteSpace: 'nowrap' }}>{metric.label}</Typography><Typography variant="body2" color="text.primary" sx={{ fontWeight: 800 }}>{metric.count}</Typography></Box>
      </Button>)}
    </Box>
  </Stack>
}