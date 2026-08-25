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

export default function FrameworkWorkspaceExperience() {
  return (
    <EnterpriseWorkspaceLayout
      title="Framework Workspace"
      description="Manage framework versions, hierarchy, relationships, mappings, and assessment usage."
    >
      <Stack spacing={2.5}>
        <WorkspaceToolbar />

        <WorkspaceSummaryCards
          cards={[
            {
              label: "Frameworks",
              value: "Managed",
            },
            {
              label: "Hierarchy",
              value: "Structured",
            },
            {
              label: "Usage",
              value: "Tracked",
            },
          ]}
        />

        <DomainWorkspaceObjectView
          title="Framework Library"
          objects={[
            {
              id: "framework-preview",
              name: "Compliance Framework",
              status: "Published",
            },
          ]}
        />

        <Card variant="outlined">
          <CardContent>
            <Typography sx={{ fontWeight: 700 }}>
              Framework Hierarchy
            </Typography>

            <Typography color="text.secondary">
              Framework, domain, control, requirement, and
              objective relationships are managed through a
              versioned hierarchy.
            </Typography>
          </CardContent>
        </Card>
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
