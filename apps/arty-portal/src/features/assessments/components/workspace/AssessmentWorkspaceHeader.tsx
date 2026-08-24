import {
  Box,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import {
  useAssessmentWorkspace,
} from "./AssessmentWorkspaceContext"


import {
  createAssessmentWorkspaceHeaderContext,
} from "../../models/assessmentWorkspaceHeaderModel"

import AssessmentWorkspaceActionToolbar from "./AssessmentWorkspaceActionToolbar"


export default function AssessmentWorkspaceHeader() {

  const {
    workspace,
    section,
  } =
    useAssessmentWorkspace()

  const context =
    createAssessmentWorkspaceHeaderContext(
      workspace,
      section,
    )

  return (
    <Box
      sx={{
        p: {
          xs: 2,
          sm: 3,
        },
        border: "1px solid",
        borderColor: "divider",
        borderRadius: 3,
      }}
    >

      <Stack spacing={2}>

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


        <Box
          sx={{
            display: "flex",
            gap: 1,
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
            label={`Progress: ${context.completionPercentage}%`}
          />

        </Box>


        <AssessmentWorkspaceActionToolbar />

        <Box
          sx={{
            display: "flex",
            gap: 1,
            flexWrap: "wrap",
          }}
        >

          <Chip
            variant="outlined"
            label={`Section: ${section}`}
          />


          <Chip
            variant="outlined"
            label="Evidence Management"
          />


          <Chip
            variant="outlined"
            label="Documentation"
          />


          <Chip
            variant="outlined"
            label="Assessment History"
          />

        </Box>


      </Stack>

    </Box>
  )
}
