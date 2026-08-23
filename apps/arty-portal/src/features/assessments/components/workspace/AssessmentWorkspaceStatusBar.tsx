import {
  Box,
  Chip,
  Divider,
  Stack,

} from '@mui/material'

import type {
  AssessmentWorkspaceReadModel,
} from '../../../../services/api/assessmentWorkspace'


interface Props {
  workspace: AssessmentWorkspaceReadModel
}


export default function AssessmentWorkspaceStatusBar(
  {
    workspace,
  }: Props,
) {
  return (
    <Box>
      <Stack
        direction="row"
        spacing={1}
        sx={{
          flexWrap: 'wrap',
          gap: 1,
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
          label={`Missing Evidence: ${workspace.missingEvidenceCount}`}
          color={
            workspace.missingEvidenceCount > 0
              ? 'warning'
              : 'default'
          }
        />

        <Chip
          label={`Findings: ${workspace.openFindings}`}
          color={
            workspace.openFindings > 0
              ? 'warning'
              : 'default'
          }
        />

        <Chip
          label={`Tasks: ${workspace.openTasks}`}
        />
      </Stack>

      <Divider
        sx={{
          mt: 2,
        }}
      />
    </Box>
  )
}
