import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { findingWorkspacePreview } from "../../models/findingWorkspacePreview"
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

export default function FindingWorkspaceExperience() {
  const { state, actions, objects, selectedObject } = useWorkspaceQuery(findingWorkspacePreview)

  const { preferences, actions: preferenceActions } = useWorkspacePreferences()

  const capability = useWorkspaceCapability("findings")

  return (
    <WorkspaceBoundaryGuard>
<EnterpriseWorkspaceLayout
      title="Findings Workspace"
      description="Manage findings, risk, ownership, remediation, evidence updates, and workflow history."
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
              label: "Findings",
              value: "Tracked",
            },
            {
              label: "Risk",
              value: "Managed",
            },
            {
              label: "Remediation",
              value: "Linked",
            },
          ]}
        />

        {objects.length === 0 ? (
<WorkspaceEmptyState message="No workspace items match the current filters" />
) : (
<InteractiveWorkspaceTable
          title="Finding Inventory"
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
              Finding Workflow
            </Typography>

            <Typography color="text.secondary">
              Severity, status, assignments, requirement
              relationships, remediation plans, evidence updates,
              approvals, and history are managed here.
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
