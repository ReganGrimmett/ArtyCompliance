import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { poamWorkspacePreview } from "../../models/poamWorkspacePreview"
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

export default function POAMWorkspaceExperience() {
  const { state, actions, objects, selectedObject } = useWorkspaceQuery(poamWorkspacePreview)

  const { preferences, actions: preferenceActions } = useWorkspacePreferences()

  const capability = useWorkspaceCapability("poam")

  return (
    <WorkspaceBoundaryGuard>
<EnterpriseWorkspaceLayout
      title="POA&M Workspace"
      description="Track remediation plans, milestones, owners, due dates, evidence, and closure readiness."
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
              label: "Remediation",
              value: "Tracked",
            },
            {
              label: "Milestones",
              value: "Managed",
            },
            {
              label: "Closure",
              value: "Governed",
            },
          ]}
        />

        {objects.length === 0 ? (
<WorkspaceEmptyState message="No workspace items match the current filters" />
) : (
<InteractiveWorkspaceTable
          title="Remediation Inventory"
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
              Remediation Lifecycle
            </Typography>

            <Typography color="text.secondary">
              Findings, milestones, ownership, due dates,
              supporting evidence, validation, approvals, and
              closure remain traceable through the POA&M.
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
