import {
  Box,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'

import {
  createAssessmentWorkspaceHeaderContext,
} from '../../models/assessmentWorkspaceHeaderModel'

import AssessmentDetailsLauncher from '../details/AssessmentDetailsLauncher'
import AssessmentWorkspaceActionToolbar from './AssessmentWorkspaceActionToolbar'

export default function AssessmentWorkspaceHeader() {
  const {
    workspace,
  } =
    useAssessmentWorkspace()

  const context =
    createAssessmentWorkspaceHeaderContext(
      workspace,
      'overview',
    )

  return (
    <Box
      sx={{
        p: {
          xs: 2,
          sm: 2.5,
        },
        border: '1px solid',
        borderColor: 'divider',
        borderRadius: 3,
      }}
    >
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg: 'minmax(0, 1fr) auto',
          },
          gap: 2,
          alignItems: 'center',
        }}
      >
        <Stack
          spacing={1.25}
          sx={{
            minWidth: 0,
          }}
        >
          <Box>
            <Typography
              variant="h5"
              sx={{
                fontWeight: 700,
              }}
            >
              {context.assessmentName}
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              {context.organizationName}
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={1}
            sx={{
              flexWrap: 'wrap',
              rowGap: 1,
            }}
          >
            <Chip
              size="small"
              label={`Lifecycle: ${workspace.lifecycleStatus}`}
            />

            <Chip
              size="small"
              label={`QA: ${workspace.qaStatus}`}
            />

            <Chip
              size="small"
              label={`Progress: ${context.completionPercentage}%`}
            />
          </Stack>
        </Stack>

        <Stack
          direction="row"
          spacing={1}
          data-testid="assessment-header-actions"
          sx={{
            justifyContent: {
              xs: 'flex-start',
              lg: 'flex-end',
            },
            alignItems: 'center',
            flexWrap: 'wrap',
            rowGap: 1,
          }}
        >
          <AssessmentWorkspaceActionToolbar />

          <AssessmentDetailsLauncher />
        </Stack>
      </Box>
    </Box>
  )
}