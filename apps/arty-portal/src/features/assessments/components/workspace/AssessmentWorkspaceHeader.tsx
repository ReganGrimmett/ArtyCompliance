import {
  Box,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"


interface Props {
  workspace: AssessmentWorkspaceReadModel
}


export default function AssessmentWorkspaceHeader({
  workspace,
}: Props) {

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
            Assessment Workspace
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Assessment execution and compliance management workspace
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
            label={`Progress: ${workspace.progress}%`}
          />

        </Box>


        <Box
          sx={{
            display: "flex",
            gap: 1,
            flexWrap: "wrap",
          }}
        >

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