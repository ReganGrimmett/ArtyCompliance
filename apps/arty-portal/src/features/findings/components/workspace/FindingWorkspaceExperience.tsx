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

export default function FindingWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="Findings Workspace"
      description="Manage findings, risk, ownership, remediation, evidence updates, and workflow history."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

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

        <DomainWorkspaceObjectView
          title="Finding Inventory"
          objects={[
            {
              id: "finding-preview",
              name: "Compliance Finding",
              status: "Open",
            },
          ]}
        />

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
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
