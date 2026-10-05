import { Paper } from '@mui/material'
import type { OrganizationArtifactLibraryItem } from '../../../../services/api/organizationArtifacts'
import type { ArtifactWorkspaceTab } from '../../models/artifactWorkspaceRouteModel'
import ArtifactWorkspaceHeader from './ArtifactWorkspaceHeader'

type Props = { artifact: OrganizationArtifactLibraryItem; onNavigateTab?: (tab: ArtifactWorkspaceTab) => void }
export default function ArtifactDetailWorkspaceHeaderPanel({ artifact, onNavigateTab }: Props) {
  return <Paper component="section" aria-label="Artifact identity and workspace context" data-testid="artifact-detail-workspace-header-panel" variant="outlined" sx={{ borderRadius: '18px', p: { xs: 2, md: 2.25 }, overflow: 'hidden' }}>
    <ArtifactWorkspaceHeader artifact={artifact} onNavigateTab={onNavigateTab} />
  </Paper>
}