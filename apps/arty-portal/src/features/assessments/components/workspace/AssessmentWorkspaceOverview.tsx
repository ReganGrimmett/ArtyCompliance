import {
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"


interface Props {
  workspace: AssessmentWorkspaceReadModel
}


export default function AssessmentWorkspaceOverview({
  workspace,
}: Props) {
  return (
    <Card>
      <CardContent>

        <Typography
          variant="h6"
        >
          Workspace Overview
        </Typography>

        <Divider
          sx={{
            my: 2,
          }}
        />

        <Stack
          direction="row"
          spacing={1}
          sx={{
            flexWrap: "wrap",
          }}
        >

          <Chip
            label={`Lifecycle: ${workspace.lifecycleStatus}`}
          />

          <Chip
            label={`QA: ${workspace.qaStatus}`}
          />

          <Chip
            label={`Progress: ${workspace.progress}%`}
          />

          <Chip
            label={`Evidence: ${workspace.evidenceCount}`}
          />

          <Chip
            label={`Findings: ${workspace.openFindings}`}
          />

          <Chip
            label={`Tasks: ${workspace.openTasks}`}
          />

        </Stack>

      </CardContent>
    </Card>
  )
}