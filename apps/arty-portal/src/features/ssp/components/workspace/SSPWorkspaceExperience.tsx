import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { sspWorkspacePreview } from "../../models/sspWorkspacePreview"
import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"
import WorkspaceSelectionPanel from "../../../shared/enterprise/components/WorkspaceSelectionPanel"
import WorkspaceTimeline from "../../../shared/enterprise/components/WorkspaceTimeline"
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

export default function SSPWorkspaceExperience() {
  const { state, actions, objects, selectedObject } = useWorkspaceQuery(sspWorkspacePreview)

  const { preferences, actions: preferenceActions } = useWorkspacePreferences()

  const capability = useWorkspaceCapability("ssp")

  return (
    <EnterpriseWorkspaceLayout
      title="SSP Workspace"
      description="Manage System Security Plan sections, implementation statements, versions, and compliance relationships."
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
              label: "Sections",
              value: "Managed",
            },
            {
              label: "Requirements",
              value: "Linked",
            },
            {
              label: "Versioning",
              value: "Tracked",
            },
          ]}
        />

        {objects.length === 0 ? (
<WorkspaceEmptyState message="No workspace items match the current filters" />
) : (
<InteractiveWorkspaceTable
          title="SSP Sections"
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
              SSP Governance
            </Typography>

            <Typography color="text.secondary">
              Sections, implementation statements, evidence,
              requirements, assessment relationships, versions,
              and change history remain governed from this
              workspace.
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
  )
}
