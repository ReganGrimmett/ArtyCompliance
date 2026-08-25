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

export default function ArtifactWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="Artifact Workspace"
      description="Manage artifact definitions, ownership, evidence relationships, collections, and lifecycle state."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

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

        <DomainWorkspaceObjectView
          title="Artifact Inventory"
          objects={[
            {
              id: "artifact-preview",
              name: "Artifact Definition",
              status: "Active",
            },
          ]}
        />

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
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
