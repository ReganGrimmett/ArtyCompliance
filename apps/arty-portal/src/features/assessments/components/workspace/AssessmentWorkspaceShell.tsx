import {
  Box,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  AssessmentWorkspaceReadModel,
} from '../../../../services/api/assessmentWorkspace'

import AssessmentWorkspaceStatusBar from './AssessmentWorkspaceStatusBar'


interface Props {
  workspace: AssessmentWorkspaceReadModel
  children?: React.ReactNode
}


export default function AssessmentWorkspaceShell(
  {
    workspace,
    children,
  }: Props,
) {
  return (
    <Stack
      spacing={3}
    >

      <Paper
        elevation={0}
        sx={{
          p: 3,
          borderRadius: 3,
        }}
      >
        <Stack spacing={2}>

          <Box>
            <Typography
              variant="h5"
              sx={{ fontWeight: 700 }}
            >
              Assessment Workspace
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              Central workspace for assessment execution,
              evidence, findings, documents, and lifecycle
              management.
            </Typography>
          </Box>

          <AssessmentWorkspaceStatusBar
            workspace={workspace}
          />

        </Stack>
      </Paper>


      {children}

    </Stack>
  )
}
