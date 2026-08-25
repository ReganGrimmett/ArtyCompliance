import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { artifactWorkspacePreview } from "../../models/artifactWorkspacePreview"
import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"
import WorkspaceSelectionPanel from "../../../shared/enterprise/components/WorkspaceSelectionPanel"
import WorkspaceTimeline from "../../../shared/enterprise/components/WorkspaceTimeline"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"
import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import { useWorkspacePreferences } from "../../../shared/enterprise/hooks/useWorkspacePreferences"
import { useWorkspaceCapability } from "../../../shared/enterprise/hooks/useWorkspaceCapability"
import WorkspaceCapabilitySummary from "../../../shared/enterprise/components/WorkspaceCapabilitySummary"
import WorkspaceViewSelector from "../../../shared/enterprise/components/WorkspaceViewSelector"
import WorkspaceActionToolbar from "../../../shared/enterprise/components/WorkspaceActionToolbar"
import WorkspaceToolbar from "../../../shared/enterprise/components/WorkspaceToolbar"
import WorkspaceSummaryCards from "../../../shared/enterprise/components/WorkspaceSummaryCards"
import WorkspaceEmptyState from "../../../shared/enterprise/components/WorkspaceEmptyState"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

export default function ArtifactWorkspaceExperience() {
  const { state, actions, objects, selectedObject } = useWorkspaceQuery(artifactWorkspacePreview)

  const { preferences, actions: preferenceActions } = useWorkspacePreferences()

  const capability = useWorkspaceCapability("artifacts")

  return (
    <WorkspaceBoundaryGuard>
<EnterpriseWorkspaceLayout
      title="Artifact Workspace"
      description="Manage artifact definitions, ownership, evidence relationships, collections, and lifecycle state."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

<WorkspaceActionToolbar />

<WorkspaceCapabilitySummary capability={capability} />

<WorkspaceViewSelector
viewMode={preferences.viewMode}
onChange={preferenceActions.setViewMode}
/>

<WorkspaceSearchToolbar
search={state.search}
onSearch={actions.setSearch}
/>

        <WorkspaceSummaryCards
          cards={[
            {
              label: "Lifecycle",
              value: "Active",
            },
            {
              label: "Ownership",
              value: "Governed",
            },
            {
              label: "Evidence",
              value: "Linked",
            },
          ]}
        />

        {objects.length === 0 ? (
<WorkspaceEmptyState message="No workspace items match the current filters" />
) : (
<InteractiveWorkspaceTable
          title="Artifact Inventory"
          rows={objects}
columns={[
{
field:"name",
label:"Name",
},
{
field:"status",
label:"Status",
},
]}
onSelect={actions.selectObject}
        />
        )}

        <Card variant="outlined">
          <CardContent>
            <Typography sx={{ fontWeight: 700 }}>
              Artifact Governance
            </Typography>

            <Typography color="text.secondary">
              Provider and organization ownership boundaries,
              applicability, evidence packages, versions, and
              automation remain governed through the artifact
              lifecycle.
            </Typography>
          </CardContent>
        </Card>

<WorkspaceSelectionPanel object={selectedObject} />

<WorkspaceTimeline
events={[
{
id:"workspace-init",
message:"Workspace activity initialized",
},
]}
/>
</Stack>
    </EnterpriseWorkspaceLayout>
</WorkspaceBoundaryGuard>
  )
}
