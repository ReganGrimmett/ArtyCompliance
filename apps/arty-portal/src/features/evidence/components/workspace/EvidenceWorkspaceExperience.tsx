import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { evidenceWorkspacePreview } from "../../models/evidenceWorkspacePreview"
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

export default function EvidenceWorkspaceExperience() {
  const { state, actions, objects, selectedObject } = useWorkspaceQuery(evidenceWorkspacePreview)

  const { preferences, actions: preferenceActions } = useWorkspacePreferences()

  const capability = useWorkspaceCapability("evidence")

  return (
    <WorkspaceBoundaryGuard>
<EnterpriseWorkspaceLayout
      title="Evidence Workspace"
      description="Manage evidence collection, validation, health, review state, and compliance relationships."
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
              label: "Evidence Health",
              value: "Tracked",
            },
            {
              label: "Review",
              value: "Managed",
            },
            {
              label: "Requirements",
              value: "Linked",
            },
          ]}
        />

        {objects.length === 0 ? (
<WorkspaceEmptyState message="No workspace items match the current filters" />
) : (
<InteractiveWorkspaceTable
          title="Evidence Inventory"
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
              Evidence Lifecycle
            </Typography>

            <Typography color="text.secondary">
              Collection requests, uploads, review, validation,
              expiration, historical versions, and requirement
              relationships are managed from this workspace.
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
