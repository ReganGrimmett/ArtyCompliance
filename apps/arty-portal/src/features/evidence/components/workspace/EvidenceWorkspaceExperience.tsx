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

export default function EvidenceWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="Evidence Workspace"
      description="Manage evidence collection, validation, health, review state, and compliance relationships."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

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

        <DomainWorkspaceObjectView
          title="Evidence Inventory"
          objects={[
            {
              id: "evidence-preview",
              name: "Evidence Item",
              status: "Available",
            },
          ]}
        />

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
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
