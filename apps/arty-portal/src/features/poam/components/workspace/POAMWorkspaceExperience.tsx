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

export default function POAMWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="POA&M Workspace"
      description="Track remediation plans, milestones, owners, due dates, evidence, and closure readiness."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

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

        <DomainWorkspaceObjectView
          title="Remediation Inventory"
          objects={[
            {
              id: "poam-preview",
              name: "Remediation Plan",
              status: "In Progress",
            },
          ]}
        />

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
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
