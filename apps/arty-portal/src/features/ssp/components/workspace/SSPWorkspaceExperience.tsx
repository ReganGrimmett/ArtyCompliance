import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceToolbar from "../../../shared/enterprise/components/WorkspaceToolbar"
import WorkspaceSummaryCards from "../../../shared/enterprise/components/WorkspaceSummaryCards"
import DomainWorkspaceObjectView from "../../../shared/enterprise/components/DomainWorkspaceObjectView"

export default function SSPWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="SSP Workspace"
      description="Manage System Security Plan sections, implementation statements, versions, and compliance relationships."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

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

        <DomainWorkspaceObjectView
          title="SSP Sections"
          objects={[
            {
              id: "ssp-preview",
              name: "System Security Plan Section",
              status: "In Progress",
            },
          ]}
        />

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
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
